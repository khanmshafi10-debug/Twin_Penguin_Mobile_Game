import os
import json
import struct
import numpy as np
from PIL import Image

def load_glb(path):
    with open(path, 'rb') as f:
        magic, version, total_len = struct.unpack('<4sII', f.read(12))
        assert magic == b'glTF'
        chunk_len, chunk_type = struct.unpack('<I4s', f.read(8))
        json_data = json.loads(f.read(chunk_len).decode('utf-8'))
        bin_len, bin_type = struct.unpack('<I4s', f.read(8))
        bin_data = f.read(bin_len)
    return json_data, bin_data

def get_buffer(gltf, bin_data, accessor_idx):
    acc = gltf['accessors'][accessor_idx]
    bv = gltf['bufferViews'][acc['bufferView']]
    offset = bv.get('byteOffset', 0) + acc.get('byteOffset', 0)
    count = acc['count']
    ctype = acc['componentType']
    type_str = acc['type']

    components = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[type_str]

    if ctype == 5126: # FLOAT
        dtype = np.float32
    elif ctype == 5123: # UNSIGNED_SHORT
        dtype = np.uint16
    elif ctype == 5125: # UNSIGNED_INT
        dtype = np.uint32
    elif ctype == 5121: # UNSIGNED_BYTE
        dtype = np.uint8
    else:
        raise ValueError(f"Unsupported componentType {ctype}")

    data = np.frombuffer(bin_data, dtype=dtype, count=count * components, offset=offset)
    if components > 1:
        data = data.reshape(count, components)
    return data

def quaternion_matrix(q):
    x, y, z, w = q
    return np.array([
        [1 - 2*y*y - 2*z*z, 2*x*y - 2*z*w, 2*x*z + 2*y*w, 0],
        [2*x*y + 2*z*w, 1 - 2*x*x - 2*z*z, 2*y*z - 2*x*w, 0],
        [2*x*z - 2*y*w, 2*y*z + 2*x*w, 1 - 2*x*x - 2*y*y, 0],
        [0, 0, 0, 1]
    ], dtype=np.float32)

def get_node_matrix(node):
    if 'matrix' in node:
        return np.array(node['matrix'], dtype=np.float32).reshape(4, 4).T
    m = np.eye(4, dtype=np.float32)
    if 'scale' in node:
        s = node['scale']
        sm = np.diag([s[0], s[1], s[2], 1.0])
        m = m @ sm
    if 'rotation' in node:
        rm = quaternion_matrix(node['rotation'])
        m = m @ rm
    if 'translation' in node:
        t = node['translation']
        tm = np.eye(4, dtype=np.float32)
        tm[0, 3] = t[0]
        tm[1, 3] = t[1]
        tm[2, 3] = t[2]
        m = tm @ m
    return m

def extract_triangles(glb_path):
    gltf, bin_data = load_glb(glb_path)
    materials = gltf.get('materials', [])

    # Calculate global transforms for nodes
    nodes = gltf.get('nodes', [])
    world_matrices = [np.eye(4, dtype=np.float32) for _ in nodes]

    def traverse(node_idx, parent_mat):
        node = nodes[node_idx]
        local_m = get_node_matrix(node)
        world_m = parent_mat @ local_m
        world_matrices[node_idx] = world_m
        for child in node.get('children', []):
            traverse(child, world_m)

    roots = gltf.get('scenes', [{}])[0].get('nodes', list(range(len(nodes))))
    for r in roots:
        traverse(r, np.eye(4, dtype=np.float32))

    all_triangles = [] # list of (v0, v1, v2, normal, color)

    for node_idx, node in enumerate(nodes):
        if 'mesh' not in node:
            continue
        mesh = gltf['meshes'][node['mesh']]
        mat4 = world_matrices[node_idx]

        for prim in mesh.get('primitives', []):
            if 'POSITION' not in prim['attributes'] or 'indices' not in prim:
                continue

            positions = get_buffer(gltf, bin_data, prim['attributes']['POSITION'])
            indices = get_buffer(gltf, bin_data, prim['indices'])

            # Material color
            mat_idx = prim.get('material')
            color = [0.1, 0.1, 0.15, 1.0] # default dark
            if mat_idx is not None and mat_idx < len(materials):
                pbr = materials[mat_idx].get('pbrMetallicRoughness', {})
                color = pbr.get('baseColorFactor', [0.8, 0.8, 0.8, 1.0])

            # Transform positions to world space
            pos_h = np.hstack([positions, np.ones((len(positions), 1), dtype=np.float32)])
            world_pos = (mat4 @ pos_h.T).T[:, :3]

            tris = indices.reshape(-1, 3)
            v0 = world_pos[tris[:, 0]]
            v1 = world_pos[tris[:, 1]]
            v2 = world_pos[tris[:, 2]]

            all_triangles.append((v0, v1, v2, color))

    return all_triangles

def render_model(triangles, width=320, height=320, yaw_deg=-15, pitch_deg=6):
    # Render at 2x resolution for super-sampled anti-aliased studio quality
    render_w = width * 2
    render_h = height * 2

    # Compute bounding box
    all_v = np.vstack([np.vstack([t[0], t[1], t[2]]) for t in triangles])
    center = (all_v.max(axis=0) + all_v.min(axis=0)) * 0.5
    size = all_v.max(axis=0) - all_v.min(axis=0)
    max_dim = max(size[0], size[1], size[2])

    # Rotation matrix
    yaw = np.radians(yaw_deg)
    pitch = np.radians(pitch_deg)

    Ry = np.array([
        [np.cos(yaw), 0, np.sin(yaw)],
        [0, 1, 0],
        [-np.sin(yaw), 0, np.cos(yaw)]
    ], dtype=np.float32)

    Rx = np.array([
        [1, 0, 0],
        [0, np.cos(pitch), -np.sin(pitch)],
        [0, np.sin(pitch), np.cos(pitch)]
    ], dtype=np.float32)

    R = Rx @ Ry

    # Setup studio 3-point balanced lighting
    # Key light: Front-top-left (warm studio light)
    key_light = np.array([0.35, 0.65, 0.65], dtype=np.float32)
    key_light /= np.linalg.norm(key_light)

    # Fill light: Front-bottom-right (cool ambient bounce)
    fill_light = np.array([-0.45, 0.25, 0.55], dtype=np.float32)
    fill_light /= np.linalg.norm(fill_light)

    # Rim light: Top-back (accentuates edges so black meshes don't blend into dark backgrounds)
    rim_light = np.array([0.0, 0.85, -0.50], dtype=np.float32)
    rim_light /= np.linalg.norm(rim_light)

    # Transform all triangles to view space
    scale = (min(render_w, render_h) * 0.40) / (max_dim * 0.5)

    processed_tris = []
    for v0, v1, v2, color in triangles:
        p0 = (v0 - center) @ R.T
        p1 = (v1 - center) @ R.T
        p2 = (v2 - center) @ R.T

        # Compute face normal in view space
        edge1 = p1 - p0
        edge2 = p2 - p0
        normals = np.cross(edge1, edge2)
        norm_len = np.linalg.norm(normals, axis=1, keepdims=True)
        norm_len[norm_len == 0] = 1.0
        normals /= norm_len

        # Backface culling
        front_facing = normals[:, 2] > -0.08
        p0 = p0[front_facing]
        p1 = p1[front_facing]
        p2 = p2[front_facing]
        normals = normals[front_facing]

        if len(p0) == 0:
            continue

        # Balanced studio lighting calculation - eliminates harsh black/white contrast
        diff_key = np.maximum(0, normals @ key_light) * 0.42
        diff_fill = np.maximum(0, normals @ fill_light) * 0.28
        diff_rim = np.maximum(0, normals @ rim_light) * 0.25

        # Base ambient is high enough (0.58) so black plumage remains readable charcoal navy
        ambient = 0.58
        total_light = np.clip(ambient + diff_key + diff_fill + diff_rim, 0.0, 1.45)

        # Base color RGBA with tone mapping
        rgb = np.array(color[:3], dtype=np.float32)
        # Brighten dark plumage slightly so details are clearly visible
        if np.mean(rgb) < 0.20:
            rgb = np.maximum(rgb, [0.14, 0.16, 0.22])

        colors = np.clip(total_light[:, None] * rgb, 0.0, 1.0)

        # Perspective projection
        z_offset = 2.8
        for i in range(len(p0)):
            tz0, tz1, tz2 = p0[i, 2] + z_offset, p1[i, 2] + z_offset, p2[i, 2] + z_offset
            if tz0 <= 0 or tz1 <= 0 or tz2 <= 0:
                continue

            sx0 = render_w * 0.5 + (p0[i, 0] * scale) / (tz0 * 0.38)
            sy0 = render_h * 0.52 - (p0[i, 1] * scale) / (tz0 * 0.38)
            sx1 = render_w * 0.5 + (p1[i, 0] * scale) / (tz1 * 0.38)
            sy1 = render_h * 0.52 - (p1[i, 1] * scale) / (tz1 * 0.38)
            sx2 = render_w * 0.5 + (p2[i, 0] * scale) / (tz2 * 0.38)
            sy2 = render_h * 0.52 - (p2[i, 1] * scale) / (tz2 * 0.38)

            mean_z = (tz0 + tz1 + tz2) / 3.0
            processed_tris.append((sx0, sy0, sx1, sy1, sx2, sy2, mean_z, colors[i]))

    # Sort triangles back-to-front
    processed_tris.sort(key=lambda t: t[6], reverse=True)

    # Rasterize triangles at high-res
    from PIL import ImageDraw
    hi_img = Image.new('RGBA', (render_w, render_h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(hi_img)

    for sx0, sy0, sx1, sy1, sx2, sy2, z, col in processed_tris:
        c = (int(col[0] * 255), int(col[1] * 255), int(col[2] * 255), 255)
        draw.polygon([(sx0, sy0), (sx1, sy1), (sx2, sy2)], fill=c)

    # Super-sample downsample with Lanczos filter for smooth anti-aliasing
    final_img = hi_img.resize((width, height), Image.Resampling.LANCZOS)
    return final_img

def main():
    models = {
        'character_classic': 'assets/game/models/props/Classic_Penguin_Master.glb',
        'character_cool': 'assets/game/models/props/Cool_Penguin.glb',
        'character_explorer': 'assets/game/models/props/Explorer_Penguin.glb',
        'character_king': 'assets/game/models/props/King_Penguin.glb',
        'character_scarf': 'assets/game/models/props/Scarf_Penguin.glb',
        'character_olaf': 'assets/game/models/props/Prop_Snowman.glb',
    }

    out_dir = 'assets/game/images/skins'
    os.makedirs(out_dir, exist_ok=True)

    for skin_id, glb_path in models.items():
        print(f"Rendering {skin_id} from {glb_path}...")
        try:
            triangles = extract_triangles(glb_path)
            img = render_model(triangles, width=320, height=320, yaw_deg=-14, pitch_deg=5)
            out_path = os.path.join(out_dir, f"{skin_id}.png")
            img.save(out_path, 'PNG')
            print(f"  -> Saved {out_path} ({os.path.getsize(out_path)} bytes)")
        except Exception as e:
            print(f"  Error rendering {skin_id}: {e}")

if __name__ == '__main__':
    main()

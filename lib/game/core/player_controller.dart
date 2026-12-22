import 'dart:math' as math;

/// Actions a penguin character can perform.
enum PenguinAction { run, jump, slide, hit }

/// PlayerController - Controls movement physics, smooth lane interpolation,
/// jump, and slide for one penguin in pure Dart.
class PlayerController {
  final String side; // 'left' or 'right'

  // Track lane setup
  // 3 lanes: -1 (inner/left), 0 (center), 1 (outer/right)
  static const double laneSpacing = 1.4;
  late final double centerOffset;
  int currentLane = 0; // -1, 0, 1
  double targetX = 0.0;

  // 3D Position
  double posX = 0.0;
  double posY = 0.0;
  double posZ = 0.0;

  // Physics constants matching exact original engine parameters
  double jumpVelocity = 0.0;
  static const double gravity = -30.0;
  static const double jumpForce = 9.8;
  bool isJumping = false;
  bool isSliding = false;
  bool isCrashed = false;

  double slideTimer = 0.0;
  static const double slideDuration = 0.75; // seconds

  PenguinAction currentAction = PenguinAction.run;
  void Function(String event)? onEvent;

  PlayerController({required this.side}) {
    centerOffset = (side == 'left') ? -3.1 : 3.1;
    reset();
  }

  double getLaneX(int laneIndex) {
    return centerOffset + laneIndex * laneSpacing;
  }

  void reset([double startZ = 0.0]) {
    currentLane = 0;
    targetX = centerOffset;
    posX = centerOffset;
    posY = 0.0;
    posZ = startZ;
    jumpVelocity = 0.0;
    isJumping = false;
    isSliding = false;
    isCrashed = false;
    slideTimer = 0.0;
    currentAction = PenguinAction.run;
  }

  void revive() {
    jumpVelocity = 0.0;
    isJumping = false;
    isSliding = false;
    isCrashed = false;
    slideTimer = 0.0;
    currentAction = PenguinAction.run;
  }

  void moveLeft() {
    if (isCrashed) return;
    if (currentLane > -1) {
      currentLane--;
      targetX = getLaneX(currentLane);
      onEvent?.call('lane_shift');
    }
  }

  void moveRight() {
    if (isCrashed) return;
    if (currentLane < 1) {
      currentLane++;
      targetX = getLaneX(currentLane);
      onEvent?.call('lane_shift');
    }
  }

  void jump() {
    if (isCrashed || isJumping) return;

    // If currently sliding, cancel slide immediately to jump
    if (isSliding) {
      isSliding = false;
      slideTimer = 0.0;
    }

    isJumping = true;
    jumpVelocity = jumpForce;
    currentAction = PenguinAction.jump;
    onEvent?.call('jump');
  }

  void slide() {
    if (isCrashed) return;

    // If jumping, dive down fast to slide
    if (isJumping) {
      jumpVelocity = -18.0; // Fast slam down
    }

    isSliding = true;
    slideTimer = slideDuration;
    currentAction = PenguinAction.slide;
    onEvent?.call('slide');
  }

  void triggerCrash() {
    isCrashed = true;
    currentAction = PenguinAction.hit;
    onEvent?.call('crash');
  }

  void update(double deltaTime, double forwardSpeed) {
    if (isCrashed) return;

    // 1. Forward movement along -Z
    posZ -= forwardSpeed * deltaTime;

    // 2. Smooth lane interpolation (X-axis)
    posX += (targetX - posX) * math.min(1.0, 16.0 * deltaTime);

    // 3. Jump physics (Y-axis)
    if (isJumping) {
      posY += jumpVelocity * deltaTime;
      jumpVelocity += gravity * deltaTime;

      if (posY <= 0.0) {
        posY = 0.0;
        isJumping = false;
        jumpVelocity = 0.0;
        onEvent?.call('land');

        if (!isSliding) {
          currentAction = PenguinAction.run;
        }
      }
    }

    // 4. Slide duration countdown
    if (isSliding) {
      slideTimer -= deltaTime;
      if (slideTimer <= 0.0) {
        isSliding = false;
        if (!isJumping) {
          currentAction = PenguinAction.run;
        }
      }
    }
  }
}

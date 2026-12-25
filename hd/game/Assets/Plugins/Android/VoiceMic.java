package com.twinpenguin.voice;

import android.media.AudioFormat;
import android.media.AudioRecord;
import android.media.MediaRecorder;
import android.media.audiofx.AcousticEchoCanceler;
import android.os.Process;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.ShortBuffer;

/** Reads the microphone for the voice chat: 16 kHz, one channel, into a ring that the game reads directly. Nothing is stored anywhere else. */
public final class VoiceMic implements Runnable {
    public static final int RING = 16384;
    public static final ByteBuffer buf = ByteBuffer.allocateDirect(RING * 2).order(ByteOrder.nativeOrder());
    /** Samples read since the start. */
    public static volatile int count;
    /** 0 off, 1 running, 2 failed. */
    public static volatile int state;
    public static volatile String how = "";
    private static VoiceMic now;
    private final Thread thread = new Thread(this, "voice mic");
    private volatile boolean run = true;

    public static synchronized void start() {
        stop();
        count = 0;
        state = 1;
        now = new VoiceMic();
        now.thread.start();
    }

    public static synchronized void stop() {
        if (now != null) {
            now.run = false;
            try {
                now.thread.join(500);
            } catch (InterruptedException e) {
                Thread.currentThread().interrupt();
            }
            now = null;
        }
        state = 0;
    }

    private static AudioRecord open(int source) {
        AudioRecord r = null;
        try {
            int min = AudioRecord.getMinBufferSize(16000, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT);
            if (min <= 0) return null;
            r = new AudioRecord(source, 16000, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT, Math.max(min * 2, 6400));
            if (r.getState() == AudioRecord.STATE_INITIALIZED) {
                r.startRecording();
                if (r.getRecordingState() == AudioRecord.RECORDSTATE_RECORDING) return r;
            }
        } catch (RuntimeException e) {
            // no permission, or another app holds the microphone
        }
        if (r != null) r.release();
        return null;
    }

    @Override
    public void run() {
        Process.setThreadPriority(Process.THREAD_PRIORITY_URGENT_AUDIO);
        String name = "call";
        AudioRecord rec = open(MediaRecorder.AudioSource.VOICE_COMMUNICATION);
        if (rec == null) {
            name = "plain";
            rec = open(MediaRecorder.AudioSource.MIC);
        }
        if (rec == null) {
            if (run) state = 2;
            return;
        }
        AcousticEchoCanceler echo = null;
        try {
            // the phone's own echo remover, when it has one; the game removes the rest
            if (AcousticEchoCanceler.isAvailable()) {
                echo = AcousticEchoCanceler.create(rec.getAudioSessionId());
                if (echo != null) echo.setEnabled(true);
            }
        } catch (RuntimeException e) {
            echo = null;
        }
        how = name + (echo != null ? ", echo remover" : "");
        ShortBuffer ring = buf.asShortBuffer();
        short[] piece = new short[160];
        int at = 0;
        boolean failed = false;
        while (run) {
            int n = rec.read(piece, 0, piece.length);
            if (n < 0) {
                failed = true;
                break;
            }
            for (int i = 0; i < n; i++) ring.put((at + i) & (RING - 1), piece[i]);
            at += n;
            count = at;
        }
        try {
            rec.stop();
        } catch (RuntimeException e) {
            // already stopped
        }
        if (echo != null) echo.release();
        rec.release();
        if (failed && run) state = 2;
    }
}

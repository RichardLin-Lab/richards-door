package com.genymobile.scrcpy.control;

import com.genymobile.scrcpy.FakeContext;
import android.app.KeyguardManager;
import android.content.Context;
import android.os.Build;
import android.os.PowerManager;

/**
 * Check Android independently of the PC refresh. A user can explicitly
 * connect the hardware keyboard for the current lock screen only.
 */
public final class InputGate {
    public enum State { UNLOCKED, LOCKED, ASLEEP, UNKNOWN }

    private KeyguardManager keyguard;
    private PowerManager power;

    static final class KeyboardSession {
        static final int KEYBOARD_ID = 1; // SC_HID_ID_KEYBOARD
        private static final long DISPLAY_GRACE_MS = 30_000;
        private boolean requested;
        private boolean active;
        private boolean acknowledged;
        private long holdUntil;

        synchronized boolean select(boolean on, State state, boolean present, boolean panelOff, long now) {
            requested = on;
            acknowledged = false;
            active = on && state == State.LOCKED && present && !panelOff;
            holdUntil = active ? now + DISPLAY_GRACE_MS : 0;
            return active;
        }

        synchronized boolean holdDisplay(State state, long now) {
            return active && state == State.LOCKED && now < holdUntil;
        }

        // One transport acknowledgement per attachment. Exclude releases
        // and the keyboard's automatic Num Lock / Caps Lock synchronization.
        synchronized boolean firstDelivery(boolean written, byte[] report) {
            if (!active || acknowledged || !written || report.length != 8) {
                return false;
            }
            for (int i = 2; i < report.length; i++) {
                int usage = report[i] & 0xff;
                if (usage > 3 && usage != 0x39 && usage != 0x53) {
                    acknowledged = true;
                    return true;
                }
            }
            return false;
        }

        synchronized boolean expire(State state) {
            if (active && state != State.LOCKED) {
                active = false;
                return true;
            }
            return false;
        }

        synchronized boolean permitsReport(State state, int id, int size, boolean panelOff) {
            // During the handoff, discard late key events until the client
            // acknowledges the end of the keyboard-only session.
            if (!requested) {
                return state == State.UNLOCKED;
            }
            return active && state == State.LOCKED && id == KEYBOARD_ID && size == 8 && !panelOff;
        }
    }

    public synchronized State state() {
        try {
            if (keyguard == null || power == null) {
                Context context = FakeContext.get();
                keyguard = (KeyguardManager) context.getSystemService(Context.KEYGUARD_SERVICE);
                power = (PowerManager) context.getSystemService(Context.POWER_SERVICE);
            }
            if (keyguard == null || power == null) {
                return State.UNKNOWN;
            }
            if (!power.isInteractive()) {
                return State.ASLEEP;
            }
            if (keyguard.isKeyguardLocked() || (Build.VERSION.SDK_INT >= 23 && keyguard.isDeviceLocked())) {
                return State.LOCKED;
            }
            return State.UNLOCKED;
        } catch (RuntimeException | LinkageError e) {
            return State.UNKNOWN;
        }
    }

    static boolean permits(State state, int type, boolean on) {
        if (state == State.UNLOCKED) {
            return true;
        }
        // Keep video, media scanning and device cleanup independent of user input.
        switch (type) {
            case ControlMessage.TYPE_RESET_VIDEO:
            case ControlMessage.TYPE_SCAN_FILE:
            case ControlMessage.TYPE_UHID_CREATE:
            case ControlMessage.TYPE_UHID_DESTROY:
                return true;
            case ControlMessage.TYPE_SET_DISPLAY_POWER:
                return on;
            default:
                return false;
        }
    }
}

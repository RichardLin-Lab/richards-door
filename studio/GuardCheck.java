package com.genymobile.scrcpy.control;

import android.os.Looper;
import android.os.SystemClock;
import android.view.MotionEvent;
import com.genymobile.scrcpy.Workarounds;
import com.genymobile.scrcpy.device.Device;
import com.genymobile.scrcpy.model.Point;
import java.io.ByteArrayInputStream;

/** Read-only by default. Optional display test requests temporary user activity only. */
public final class GuardCheck {
    public static void main(String[] args) throws Exception {
        if (Looper.getMainLooper() == null) {
            Looper.prepareMainLooper();
        }
        Workarounds.apply();
        if (args.length == 1 && "display".equals(args[0])) {
            InputGate gate = new InputGate();
            long started = SystemClock.uptimeMillis();
            InputGate.KeyboardSession session = new InputGate.KeyboardSession();
            if (!session.select(true, gate.state(), true, false, started)) {
                System.out.println("No active lock screen. Display probe skipped.");
                return;
            }
            for (int i = 0; i <= 10; i++) {
                InputGate.State state = gate.state();
                long now = SystemClock.uptimeMillis();
                System.out.println((now - started) + " ms: " + state);
                if (!session.holdDisplay(state, now)) {
                    break;
                }
                Device.keepActive(0);
                Thread.sleep(4000);
            }
            return;
        }
        int checks = 0;
        for (InputGate.State state : InputGate.State.values()) {
            for (int type = -1; type <= 23; type++) {
                for (boolean on : new boolean[]{false, true}) {
                    boolean allowed = state == InputGate.State.UNLOCKED || (type == 10 && on)
                            || type == 12 || type == 14 || type == 17 || type == 22;
                    if (InputGate.permits(state, type, on) != allowed) {
                        throw new AssertionError(state + " type " + type + " display " + on);
                    }
                    checks++;
                }
            }
        }
        System.out.println("PASS " + checks + " guard decisions");
        ControlMessageReader reader = new ControlMessageReader(new ByteArrayInputStream(new byte[]{23, 1, 23, 0}));
        ControlMessage begin = reader.read();
        ControlMessage end = reader.read();
        if (begin.getType() != 23 || !begin.getOn() || end.getType() != 23 || end.getOn()) {
            throw new AssertionError("keyboard session protocol");
        }
        int reports = 0;
        for (InputGate.State state : InputGate.State.values()) {
            for (int flags = 0; flags < 32; flags++) {
                boolean enabled = (flags & 1) != 0;
                boolean present = (flags & 2) != 0;
                boolean panelOff = (flags & 4) != 0;
                int id = (flags & 8) != 0 ? 1 : 2;
                int length = (flags & 16) != 0 ? 8 : 4;
                InputGate.KeyboardSession session = new InputGate.KeyboardSession();
                session.select(enabled, state, present, panelOff, 5000);
                boolean expected = enabled ? (state == InputGate.State.LOCKED && flags == 27)
                                           : state == InputGate.State.UNLOCKED;
                if (session.permitsReport(state, id, length, panelOff) != expected) {
                    throw new AssertionError("keyboard state " + state + " " + flags);
                }
                reports++;
            }
        }
        InputGate.KeyboardSession session = new InputGate.KeyboardSession();
        session.select(true, InputGate.State.LOCKED, true, false, 5000);
        if (!session.holdDisplay(InputGate.State.LOCKED, 34999) || session.holdDisplay(InputGate.State.LOCKED, 35000)
                || session.holdDisplay(InputGate.State.ASLEEP, 6000)) {
            throw new AssertionError("display grace bounds");
        }
        if (!session.expire(InputGate.State.UNLOCKED)
                || session.permitsReport(InputGate.State.UNLOCKED, 1, 8, false)
                || session.permitsReport(InputGate.State.LOCKED, 1, 8, false)) {
            throw new AssertionError("late report");
        }
        session.select(false, InputGate.State.UNLOCKED, true, false, 6000);
        if (!session.permitsReport(InputGate.State.UNLOCKED, 1, 8, false)) {
            throw new AssertionError("normal keyboard did not resume");
        }
        System.out.println("PASS " + reports + " keyboard mode decisions, end and resume");
        // Synthetic bookkeeping only. No motion, key or clipboard events sent to Android.
        PointersState points = new PointersState();
        MotionEvent.PointerProperties[] props = new MotionEvent.PointerProperties[2];
        MotionEvent.PointerCoords[] coords = new MotionEvent.PointerCoords[2];
        for (int i = 0; i < 2; i++) {
            props[i] = new MotionEvent.PointerProperties();
            coords[i] = new MotionEvent.PointerCoords();
            Pointer pointer = points.get(points.getPointerIndex(10 + i));
            pointer.setPoint(new Point(20 + i, 40 + i));
        }
        if (points.cancel(props, coords) != 2 || points.hasPointer(10) || points.hasPointer(11)
                || points.cancel(props, coords) != 0 || coords[0].x != 20 || coords[1].y != 41) {
            throw new AssertionError("gesture cancellation");
        }
        System.out.println("PASS synthetic two-pointer cancellation");
        InputGate gate = new InputGate();
        System.out.println("Android reports " + gate.state());
        long start = System.nanoTime();
        for (int i = 0; i < 100; i++) {
            if (gate.state() == InputGate.State.UNKNOWN) {
                throw new AssertionError("Unable to confirm lock status");
            }
        }
        System.out.println("100 checks in " + (System.nanoTime() - start) / 1000000 + " ms");
    }
}

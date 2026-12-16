package com.genymobile.scrcpy.control;

import java.io.ByteArrayInputStream;

/** JVM protocol check only. No Android service, sockets or user input. */
public final class OfflineReportCheck {
    public static void main(String[] args) throws Exception {
        InputGate.KeyboardSession session = new InputGate.KeyboardSession();
        InputGate.State locked=InputGate.State.LOCKED;
        byte[] wire = {23,1,13,0,1,0,8,0,0,4,0,0,0,0,0,23,0};
        ControlMessageReader reader=new ControlMessageReader(new ByteArrayInputStream(wire));
        ControlMessage on=reader.read();
        ControlMessage report=reader.read();
        ControlMessage off=reader.read();
        if(!session.select(on.getOn(),locked,true,false,0) || report.getType()!=13
                || !session.permitsReport(locked,report.getId(),report.getData().length,false))throw new AssertionError();
        for(byte usage : new byte[]{0,1,0x39,0x53}) {
            if(session.firstDelivery(true,new byte[]{0,0,usage,0,0,0,0,0}))throw new AssertionError();
        }
        if(session.firstDelivery(false,report.getData())||!session.firstDelivery(true,report.getData())
                ||session.firstDelivery(true,report.getData()))throw new AssertionError();
        if(session.select(off.getOn(),locked,true,false,0)||session.firstDelivery(true,report.getData()))throw new AssertionError();
        session.select(true,locked,true,false,1);
        if(!session.firstDelivery(true,report.getData()))throw new AssertionError();
        session.expire(InputGate.State.ASLEEP);
        if(session.firstDelivery(true,report.getData()))throw new AssertionError();
        System.out.println("PASS JVM protocol and one delivery receipt per session, no false receipt on failed write, modifiers or releases");
    }
}

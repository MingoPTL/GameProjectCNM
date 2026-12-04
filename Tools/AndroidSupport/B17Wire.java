package com.bloodwoodsurvival.support;

import java.io.DataInputStream;
import java.io.IOException;

// Layout shared with Assets/Scripts/LanCoop.cs (protocol version 1).
final class B17Wire {
    static byte[] input(int dx,int dz,float yaw,float pitch,boolean firing){
        return new byte[]{1,(byte)(1+dx),(byte)(1+dz),(byte)(yaw*255/360),
                (byte)((pitch+85)*255/170),(byte)(firing?1:0)};
    }
    static final class Frame {
        final int phase, bossHealth;
        final byte[] jpeg;
        Frame(DataInputStream in) throws IOException {
            int length=Integer.reverseBytes(in.readInt());
            phase=in.readUnsignedByte(); bossHealth=in.readUnsignedByte();
            if(length<=0 || length>640*360*3)throw new IOException("Invalid host frame");
            jpeg=new byte[length];
            in.readFully(jpeg);
        }
    }
}

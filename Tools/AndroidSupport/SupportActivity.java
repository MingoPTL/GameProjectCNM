package com.bloodwoodsurvival.support;

import android.app.Activity;
import android.os.Bundle;
import android.graphics.*;
import android.content.Context;
import android.view.*;
import android.widget.*;
import java.io.*;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.Arrays;
import java.util.LinkedHashSet;

public final class SupportActivity extends Activity {
    private static final int PORT = 27817;
    private static final byte[] FIND = "BLOODWOOD_LAN_FIND_1".getBytes(StandardCharsets.US_ASCII);
    private static final byte[] ROOM = "BLOODWOOD_LAN_ROOM_1".getBytes(StandardCharsets.US_ASCII);
    private Socket connection;
    private DatagramSocket discovery;
    private int session;
    private EditText address;
    private TextView status;
    private Button join, find;
    private Field field;
    private int dx, dz;
    private float yaw, pitch;
    private boolean fire, tapPending;
    private int dp(int n) { return Math.round(n*getResources().getDisplayMetrics().density); }

    @Override public void onCreate(Bundle saved) {
        super.onCreate(saved);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_FULLSCREEN |
                View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY);
        lobby("");
    }
    private void lobby(String message) {
        field=null;
        LinearLayout page=new LinearLayout(this);
        page.setOrientation(LinearLayout.VERTICAL); page.setGravity(Gravity.CENTER);
        page.setBackgroundColor(0xff101b1f);
        TextView title=new TextView(this); title.setText("BLOODWOOD LAN CO-OP"); title.setTextSize(24);title.setGravity(Gravity.CENTER);
        title.setTextColor(0xffe3d2aa); page.addView(title);
        find=new Button(this);find.setText("Find rooms on Wi-Fi");page.addView(find,dp(320),dp(48));
        find.setOnClickListener(v->findRooms());
        address=new EditText(this); address.setSingleLine(true); address.setHint("Windows host IPv4");
        address.setInputType(android.text.InputType.TYPE_CLASS_TEXT | android.text.InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);
        address.setText(getPreferences(0).getString("host",""));
        page.addView(address,dp(320),dp(48));
        join=new Button(this);join.setText("Join game");page.addView(join,dp(320),dp(48));
        status=new TextView(this);status.setText(message);page.addView(status);
        join.setOnClickListener(v->connect()); setContentView(page);
    }

    private void findRooms() {
        if (discovery != null || connection != null) return;
        final DatagramSocket socket;
        try { socket = new DatagramSocket(); }
        catch (SocketException error) { status.setText("Could not search. Join using the host IP."); return; }
        discovery = socket;
        find.setEnabled(false);
        status.setText("Searching on Wi-Fi…");
        new Thread(() -> {
            LinkedHashSet<String> rooms = new LinkedHashSet<>();
            try (DatagramSocket search = socket) {
                search.setBroadcast(true);
                search.setSoTimeout(350);
                LinkedHashSet<InetAddress> broadcasts = new LinkedHashSet<>();
                broadcasts.add(InetAddress.getByName("255.255.255.255"));
                java.util.Enumeration<NetworkInterface> adapters = NetworkInterface.getNetworkInterfaces();
                while (adapters != null && adapters.hasMoreElements()) {
                    for (InterfaceAddress local : adapters.nextElement().getInterfaceAddresses()) {
                        if (local.getBroadcast() != null) broadcasts.add(local.getBroadcast());
                    }
                }
                long start = android.os.SystemClock.elapsedRealtime();
                long nextSend = start;
                byte[] buffer = new byte[64];
                DatagramPacket reply = new DatagramPacket(buffer, buffer.length);
                while (android.os.SystemClock.elapsedRealtime() - start < 2000) {
                    long now = android.os.SystemClock.elapsedRealtime();
                    if (now >= nextSend) {
                        nextSend = now + 800;
                        for (InetAddress broadcast : broadcasts) {
                            try { search.send(new DatagramPacket(FIND, FIND.length, broadcast, PORT)); }
                            catch (IOException ignored) { /* Try the other Wi-Fi interface addresses. */ }
                        }
                    }
                    try {
                        reply.setLength(buffer.length);
                        search.receive(reply);
                        if (reply.getPort() == PORT && reply.getLength() == ROOM.length &&
                                Arrays.equals(ROOM, Arrays.copyOf(buffer, reply.getLength())))
                            rooms.add(reply.getAddress().getHostAddress());
                    } catch (SocketTimeoutException ignored) { /* Allow another broadcast. */ }
                }
            } catch (IOException ignored) { /* The IP field remains available. */ }
            runOnUiThread(() -> showRooms(socket, rooms));
        }, "Bloodwood room search").start();
    }

    private void showRooms(DatagramSocket search, LinkedHashSet<String> rooms) {
        if (discovery != search) return;
        discovery = null;
        find.setEnabled(true);
        if (rooms.isEmpty()) {
            status.setText("No rooms found. Check Wi-Fi or join using the host IP.");
            return;
        }
        status.setText("");
        String[] choices = rooms.toArray(new String[0]);
        new android.app.AlertDialog.Builder(this).setTitle("Join a LAN room")
                .setItems(choices, (dialog, selected) -> {
                    address.setText(choices[selected]);
                    connect();
                }).setNegativeButton(android.R.string.cancel, null).show();
    }

    private void stopDiscovery() {
        if (discovery == null) return;
        discovery.close();
        discovery = null;
        find.setEnabled(true);
    }

    private void connect() {
        String ip=address.getText().toString().trim();
        if(!android.util.Patterns.IP_ADDRESS.matcher(ip).matches() || ip.contains(":")) {
            status.setText("Enter the IPv4 address shown by ipconfig on the host.");return;
        }
        stopDiscovery();
        join.setEnabled(false);find.setEnabled(false);status.setText("Connecting to "+ip+"...");
        final int ticket=++session;
        final Socket peer=new Socket();connection=peer;
        new Thread(()->{
            try(Socket socket=peer) {
                socket.connect(new InetSocketAddress(ip,PORT),7000);socket.setTcpNoDelay(true);socket.setSoTimeout(12000);
                DataInputStream input=new DataInputStream(socket.getInputStream());
                OutputStream output=socket.getOutputStream();
                while(!socket.isClosed()) {
                    output.write(packet());output.flush();
                    B17Wire.Frame reply=new B17Wire.Frame(input);
                    int phase=reply.phase, hp=reply.bossHealth;
                    byte[] jpeg=reply.jpeg; int length=jpeg.length;
                    BitmapFactory.Options opt=new BitmapFactory.Options();opt.inJustDecodeBounds=true;
                    BitmapFactory.decodeByteArray(jpeg,0,length,opt);
                    if(opt.outWidth!=640 || opt.outHeight!=360)throw new IOException("Unexpected camera size");
                    Bitmap frame=BitmapFactory.decodeByteArray(jpeg,0,length);
                    if(frame==null)throw new IOException("Incomplete camera frame");
                    runOnUiThread(()->{
                        if(ticket!=session){frame.recycle();return;}
                        if(field==null){
                            getPreferences(0).edit().putString("host",ip).apply();
                            field=new Field(this);setContentView(field);
                        }
                        field.frame=frame;field.phase=phase;field.hp=hp;field.invalidate();
                    });
                    Thread.sleep(60);
                }
            }catch(Exception ex){runOnUiThread(()->{if(ticket==session){disconnect();lobby("Connection closed: "+ex.getMessage());}});}
        },"B17-LAN").start();
    }
    private synchronized byte[] packet() {
        boolean shoot=fire || tapPending; tapPending=false;
        return B17Wire.input(dx,dz,yaw,pitch,shoot);
    }
    private void disconnect(){
        ++session;if(connection!=null){try{connection.close();}catch(IOException ignored){} connection=null;}
        synchronized(this){dx=dz=0;fire=tapPending=false;yaw=pitch=0;}
    }
    @Override public void onBackPressed(){if(connection!=null){disconnect();lobby("");}else super.onBackPressed();}
    @Override protected void onStop(){super.onStop();stopDiscovery();if(connection!=null){disconnect();lobby("Session closed. Join again to reconnect.");}}

    private class Field extends View {
        final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG|Paint.FILTER_BITMAP_FLAG);
        Bitmap frame; int phase,hp,stick=-1,aim=-1,shot=-1;
        float sx,sy,fx,fy,r,ax,ay,kx,ky;
        Field(Context ctx){super(ctx);}
        @Override protected void onSizeChanged(int w,int h,int oldW,int oldH){
            r=Math.min(dp(54),h*.19f);sx=r*1.65f;sy=h-r*1.35f;fx=w-r*1.6f;fy=sy;
        }
        @Override protected void onDraw(Canvas c){
            int w=getWidth(),h=getHeight();c.drawColor(0xff091116);
            if(frame!=null){
                float scale=Math.min(w/640f,h/360f),ww=640*scale,hh=360*scale;
                p.setColor(-1);c.drawBitmap(frame,null,new RectF((w-ww)/2,(h-hh)/2,(w+ww)/2,(h+hh)/2),p);
            }
            p.setColor(0xbb182327);c.drawCircle(sx,sy,r,p);c.drawCircle(fx,fy,.85f*r,p);
            p.setColor(0xffc5b996);c.drawCircle(sx+kx*.56f*r,sy+ky*.56f*r,.30f*r,p);
            p.setTextSize(dp(16));p.setTextAlign(Paint.Align.CENTER);c.drawText("FIRE",fx,fy+dp(5),p);
            p.setColor(-1);c.drawLine(w/2f-5,h/2f,w/2f+5,h/2f,p);c.drawLine(w/2f,h/2f-5,w/2f,h/2f+5,p);
            p.setTextAlign(Paint.Align.LEFT);p.setShadowLayer(3,1,1,0xff000000);
            String state=phase==1?"HOST PAUSED":phase==2?"EMMA RESCUED":phase==3?"RUN ENDED":"SUPPORT";
            c.drawText(state+(hp<=100?"   |   BOSS "+hp+"%":""),dp(16),dp(28),p);p.clearShadowLayer();
        }
        private void move(float x,float y){
            kx=(x-sx)/r;ky=(y-sy)/r;float norm=(float)Math.max(1,Math.hypot(kx,ky));kx/=norm;ky/=norm;
            dx=Math.abs(kx)<.24f?0:(kx>0?1:-1);dz=Math.abs(ky)<.24f?0:(ky<0?1:-1);
        }
        @Override public boolean onTouchEvent(MotionEvent e){
            synchronized(SupportActivity.this){
                int action=e.getActionMasked(),index=e.getActionIndex(),id=e.getPointerId(index);
                float x=e.getX(index),y=e.getY(index);
                if(action==MotionEvent.ACTION_DOWN||action==MotionEvent.ACTION_POINTER_DOWN){
                    if(stick<0 && Math.hypot(x-sx,y-sy)<1.4*r){stick=id;move(x,y);}
                    else if(shot<0 && Math.hypot(x-fx,y-fy)<r){shot=id;fire=tapPending=true;if(aim<0){aim=id;ax=x;ay=y;}}
                    else if(aim<0 && x>getWidth()*.35f){aim=id;ax=x;ay=y;}
                } else if(action==MotionEvent.ACTION_MOVE){
                    int a=e.findPointerIndex(aim),s=e.findPointerIndex(stick);
                    if(a>=0){float nx=e.getX(a),ny=e.getY(a);
                        yaw=(yaw+(nx-ax)*170/getWidth()+360)%360;
                        pitch=Math.max(-85,Math.min(85,pitch+(ny-ay)*100/getHeight()));ax=nx;ay=ny;}
                    if(s>=0)move(e.getX(s),e.getY(s));
                } else if(action==MotionEvent.ACTION_POINTER_UP||action==MotionEvent.ACTION_UP||action==MotionEvent.ACTION_CANCEL){
                    boolean all=action!=MotionEvent.ACTION_POINTER_UP;
                    if(all||id==stick){stick=-1;dx=dz=0;kx=ky=0;}
                    if(all||id==shot){shot=-1;fire=false;}
                    if(all||id==aim)aim=-1;
                }
            }
            invalidate();return true;
        }
    }
}

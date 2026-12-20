package id.ranu.nativegl;
import java.io.*;
import java.net.*;
import java.util.*;
import java.util.concurrent.*;
class Lan {
 static class Peer{
  int id,level;String name;float x,z,a,cast;boolean f;volatile float px,py,dist;long seen;
  Peer(Game g,int key){id=key;name=g.name;x=g.x;z=g.z;a=g.angle;cast=g.cast;level=g.level;f=g.fishing;}
  Peer(DataInputStream d)throws IOException{
   id=d.readInt();name=d.readUTF();x=d.readFloat();z=d.readFloat();a=d.readFloat();cast=d.readFloat();level=d.readInt();f=d.readBoolean();
   if(name.length()>12||id<100000||id>999999||level<1||level>8||!Float.isFinite(x+z+a+cast))throw new IOException();
   seen=System.currentTimeMillis();dist=999;
  }
  void put(DataOutputStream d)throws IOException{d.writeInt(id);d.writeUTF(name);d.writeFloat(x);d.writeFloat(z);d.writeFloat(a);d.writeFloat(cast);d.writeInt(level);d.writeBoolean(f);}
 }
 final ConcurrentHashMap<Integer,Peer> people=new ConcurrentHashMap<>();
 final Game g;final int id;
 volatile DatagramSocket socket;volatile String status="Offline";volatile int session;
 Lan(Game game,int uid){g=game;id=uid;}
 void project(float[] m,int w,int h){
  for(Peer p:people.values()){
   float d=m[3]*p.x+m[7]*2+m[11]*p.z+m[15];
   p.px=w*.5f*(1+(m[0]*p.x+m[4]*2+m[8]*p.z+m[12])/d);
   p.py=d<.1f?-1000:h*.5f*(1-(m[1]*p.x+m[5]*2+m[9]*p.z+m[13])/d);
   p.dist=(float)Math.hypot(p.x-g.x,p.z-g.z);
  }
 }
 synchronized void stop(){session++;if(socket!=null)socket.close();socket=null;people.clear();status="Offline";}
 void open(String ip){
  stop();int token=session;status="Menyambungkan";
  new Thread(()->loop(ip,token),"Ranu-LAN").start();
 }
 static String address()throws Exception{
  for(NetworkInterface i:Collections.list(NetworkInterface.getNetworkInterfaces()))for(InetAddress a:Collections.list(i.getInetAddresses()))if(a instanceof Inet4Address&&a.isSiteLocalAddress())return a.getHostAddress();
  return "IP Wi-Fi";
 }
 void loop(String ip,int token){
  boolean host=ip.isEmpty();
  try(DatagramSocket sock=new DatagramSocket(host?17837:0)){
   synchronized(this){if(token!=session)return;socket=sock;}
   if(!host){
    if(!ip.matches("[0-9.]+"))throw new IOException();
    InetAddress a=InetAddress.getByName(ip);
    if(!a.isSiteLocalAddress()&&!a.isLoopbackAddress())throw new IOException();
    sock.connect(a,17837);
   }else{status="Host "+address();g.say(status);}
   sock.setSoTimeout(22);
   HashMap<Integer,SocketAddress> destinations=new HashMap<>();
   long next=0,last=System.currentTimeMillis();
   byte[] buf=new byte[1400];
   while(session==token){
    long now=System.currentTimeMillis();
    for(Peer p:people.values())if(now-p.seen>3700){people.remove(p.id);destinations.remove(p.id);}
    if(!host&&now-last>7000)throw new IOException();
    if(now>=next){
     next=now+70;
     ByteArrayOutputStream bytes=new ByteArrayOutputStream();DataOutputStream out=new DataOutputStream(bytes);
     out.writeInt(0x52414e37);new Peer(g,id).put(out);
     if(host)for(Peer p:people.values())p.put(out);
     byte[] data=bytes.toByteArray();
     if(host){for(SocketAddress to:destinations.values())sock.send(new DatagramPacket(data,data.length,to));}
     else sock.send(new DatagramPacket(data,data.length));
    }
    DatagramPacket packet=new DatagramPacket(buf,buf.length);
    try{sock.receive(packet);}catch(SocketTimeoutException e){continue;}
    try{
     DataInputStream d=new DataInputStream(new ByteArrayInputStream(buf,0,packet.getLength()));
     if(d.readInt()!=0x52414e37)continue;
     while(d.available()>0){
      Peer p=new Peer(d);if(p.id!=id&&(people.size()<7||people.containsKey(p.id))){
       if(host)destinations.put(p.id,packet.getSocketAddress());
       else if(!status.startsWith("Terhubung")){status="Terhubung "+ip;g.say(status);g.x=p.x+3.4f;g.z=p.z;}
       people.put(p.id,p);last=now;
      }
      if(host)break;
     }
    }catch(IOException ignored){}
   }
  }catch(Exception e){if(session==token){stop();g.say("Sesi gagal. Cek IP dan Wi-Fi.");}}
 }
}

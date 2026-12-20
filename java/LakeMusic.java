package id.ranu.audio;
import android.app.*;
import android.content.Intent;
import android.media.MediaPlayer;
import android.widget.Toast;
import android.net.Uri;

@SuppressWarnings("deprecation")
public final class LakeMusic extends Fragment {
 private MediaPlayer player;
 private boolean ready, resume;
 private static final String TAG="ranu_audio";
 private static volatile int playback=0;
 public static int state(){return playback;}
 public static void command(final Activity a,final boolean select){
  a.runOnUiThread(new Runnable(){public void run(){
   if(a.isFinishing()||a.isDestroyed()) return;
   FragmentManager manager=a.getFragmentManager();
   LakeMusic f=(LakeMusic)manager.findFragmentByTag(TAG);
   try{
    if(f==null){
     f=new LakeMusic();
     manager.beginTransaction().add(f,TAG).commitNow();
    }
    if(select||f.player==null){
     Intent i=new Intent(Intent.ACTION_OPEN_DOCUMENT);
     i.addCategory(Intent.CATEGORY_OPENABLE);
     i.setType("audio/*");
     f.startActivityForResult(i,620);
    }else if(f.ready){
     if(f.player.isPlaying()){f.player.pause(); playback=2;}
     else{f.player.start(); playback=1;}
    }
   }catch(Exception e){Toast.makeText(a,"Pemilih audio tidak tersedia",Toast.LENGTH_SHORT).show();}
  }});
 }
 private void stopTrack(){
  ready=false; resume=false; playback=0;
  if(player!=null){player.release();player=null;}
 }
 private void fail(){
  stopTrack();
  if(getActivity()!=null)Toast.makeText(getActivity(),"Lagu tidak terbaca. Coba MP3 lokal.",Toast.LENGTH_LONG).show();
 }
 public void onActivityResult(int code,int result,Intent intent){
  super.onActivityResult(code,result,intent);
  if(code!=620||result!=Activity.RESULT_OK||intent==null||intent.getData()==null)return;
  stopTrack();
  try{
   Uri uri=intent.getData();
   player=new MediaPlayer();
   player.setDataSource(getActivity(),uri);
   player.setLooping(true);
   player.setOnErrorListener(new MediaPlayer.OnErrorListener(){
    public boolean onError(MediaPlayer p,int a,int b){if(p==player)fail();return true;}
   });
   player.setOnPreparedListener(new MediaPlayer.OnPreparedListener(){
    public void onPrepared(MediaPlayer p){
     if(p!=player)return;
     ready=true;
     if(isResumed()){p.start();playback=1;}else resume=true;
    }
   });
   playback=3;
   player.prepareAsync();
  }catch(Exception e){fail();}
 }
 public void onPause(){
  if(ready && player.isPlaying()){player.pause();resume=true;}
  super.onPause();
 }
 public void onResume(){
  super.onResume();
  if(ready&&resume){resume=false;player.start();playback=1;}
 }
 public void onDestroy(){stopTrack();super.onDestroy();}
}

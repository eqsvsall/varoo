package id.ranu.nativegl;
import android.app.*;
import android.content.*;
import android.os.Bundle;
import android.view.*;
import android.widget.*;
import android.graphics.Color;
import android.opengl.GLSurfaceView;
import android.text.InputFilter;
import id.ranu.audio.LakeMusic;

public final class Lake extends Activity {
 final Game g=new Game();
 Lan net;GLSurfaceView surface;Hud hud;SharedPreferences pref;
 void full(){
  getWindow().getDecorView().setSystemUiVisibility(5894);
 }
 @Override public void onCreate(Bundle b){
  super.onCreate(b);full();getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
  pref=getSharedPreferences("ranu",0);
  int id=pref.getInt("id",100000+(int)(Math.random()*900000));pref.edit().putInt("id",id).apply();
  g.controls=pref.getInt("mode",1);g.lite=pref.getBoolean("small",false);g.rain=pref.getInt("rain",0);g.day=pref.getInt("day",0);
  g.name=pref.getString("user","Pelaut");g.fish=pref.getInt("fish",0);g.level=pref.getInt("level",1);
  net=new Lan(g,id);surface=new GLSurfaceView(this);surface.setEGLContextClientVersion(3);
  surface.setEGLConfigChooser(8,8,8,8,16,0);surface.setPreserveEGLContextOnPause(true);
  surface.setRenderer(new Scene(this,g));hud=new Hud(this);
  setContentView(surface);addContentView(hud,new ViewGroup.LayoutParams(-1,-1));
 }
 void save(){pref.edit().putInt("mode",g.controls).putBoolean("small",g.lite).putInt("rain",g.rain).putInt("day",g.day).putString("user",g.name).putInt("fish",g.fish).putInt("level",g.level).apply();}
 @Override public void onWindowFocusChanged(boolean focus){super.onWindowFocusChanged(focus);if(focus)full();}
 @Override protected void onPause(){hud.clear();save();surface.onPause();super.onPause();}
 @Override protected void onResume(){super.onResume();surface.onResume();full();}
 @Override protected void onDestroy(){net.stop();super.onDestroy();}
 @Override public void onBackPressed(){if(hud.tab>=0)hud.tab=-1;else if(hud.hidden)hud.hidden=false;else super.onBackPressed();}
 void music(boolean pick){LakeMusic.command(this,pick);}
 void edit(boolean ip){
  EditText field=new EditText(this);
  field.setSingleLine();field.setText(ip?pref.getString("ip",""):g.name);
  field.setHint(ip?"192.168.1.10":"Nama pemain");field.setFilters(new InputFilter[]{new InputFilter.LengthFilter(ip?15:12)});
  if(ip)field.setInputType(android.text.InputType.TYPE_CLASS_PHONE);
  new AlertDialog.Builder(this).setTitle(ip?"Alamat IPv4 host":"Nama pemain").setView(field).setNegativeButton("Batal",null)
  .setPositiveButton(ip?"Gabung":"Simpan",(dialog,which)->{
   String val=field.getText().toString().trim();
   if(!val.isEmpty()){
    if(ip){pref.edit().putString("ip",val).apply();net.open(val);hud.tab=-1;}
    else{g.name=val;save();}
   }
   full();
  }).show();
 }
}

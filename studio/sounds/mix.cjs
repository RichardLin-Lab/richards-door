// From an unpacked CC0 library listed in 来源.txt. Node.js and ffmpeg, build-time only.
// node path/to/mix.cjs D:\...\library  (set FFDOOR if ffmpeg isn't on PATH)
const fs=require('fs'),path=require('path'),cp=require('child_process')
const root=process.argv[2]||process.cwd(),ff=process.env.FFDOOR||'ffmpeg',hz=44100
// File, offset in seconds, gain in dB, optional tempo / reverse / trim.
const glass='glass_breaking.wav',wood='wood_close_01.ogg',metal='lightclunk1.wav'
const tracks={
 zipper:[[metal,.015,-8,1.2],['zipper-1.wav',.26,0,.764],['squeakyclick1.wav',1.205,-2,1.1]],
 castle:[['stone_door.ogg',0,7,1.43],[wood,.837,-2],['door_open_01.ogg',.994,-4,.83],['wood_squeak_02.ogg',1.07,-7,.86],['wood_close_02.ogg',1.515,-8]],
 twin:[['Audio/forceField_000.ogg',.006,-6],['Audio/doorOpen_002.ogg',.765,0],['Audio/forceField_004.ogg',.68,-4],['Audio/doorOpen_001.ogg',1.388,-2]],
 iris:[['dark_magic/fout-03.flac',0,-1,1.14,false,2.57]],
 shards:[[glass,.06,-15,1,true,.67],[glass,.70,-2]],
 sea:[['wave_03_cc0-18363__jasinski__alkaibeach.flac',0,9],['door_open_01.ogg',.47,-5],['wood_squeak_01.ogg',.75,-7,.72],[metal,1.21,-7]]
}
for(const [name,list] of Object.entries(tracks)){
 let cmd=['-v','error','-y'],filters=[]
 list.forEach(([file,start,gain,tempo=1,rev=false,len],i)=>{
  cmd.push('-i',path.resolve(root,file))
  let trim=len?'atrim=duration='+len+',':''
  filters.push('['+i+':a]'+trim+(rev?'areverse,':'')+'aresample=44100,aformat=sample_fmts=fltp:channel_layouts=stereo,'+(tempo===1?'':'atempo='+tempo+',')+'afade=t=in:d=0.005,afade=t=out:st='+(len?Math.max(.01,len/tempo-.2):9)+':d=0.18,volume='+gain+'dB,adelay='+Math.round(start*1000)+':all=1[t'+i+']')
 })
 filters.push(list.map((_,i)=>'[t'+i+']').join('')+'amix=inputs='+list.length+':normalize=0,alimiter=limit=0.90:attack=3:release=70:level=0[cue]')
 cmd.push('-filter_complex',filters.join(';'),'-map','[cue]','-map_metadata','-1','-ac','2','-ar','44100','-c:a','pcm_s16le',path.join(__dirname,name+'.wav'))
 cp.execFileSync(ff,cmd,{windowsHide:true})
}

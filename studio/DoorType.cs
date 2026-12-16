using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Markup;

// The typeface ships with the application. No fonts are installed on the PC.
internal static class DoorType {
    internal static readonly string Assets=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
        File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","SmileySans-Oblique.ttf"))?"assets":@"..\assets");
    internal static string Preference=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YingZhou","ui-font.txt");
    static readonly FontFamily Yahei=new FontFamily("Microsoft YaHei UI");
    static readonly FontFamily Display=Load();
    internal static FontFamily Body=Yahei,Headline=Display;
    internal static string Key="studio";
    static DateTime last=DateTime.MinValue;
    internal static bool Styled{get{return Key=="studio"||Key=="smiley";}}
    static FontFamily Load(){
        try{
            var uri=new Uri(Path.GetFullPath(Assets)+Path.DirectorySeparatorChar);
            var face=new FontFamily(uri,"./#Smiley Sans");
            if(face.GetTypefaces().Any(t=>t.FontFamily!=null))return face;
        }catch(Exception){}
        return Yahei;
    }
    internal static List<string> Available(){
        var names=new List<string>{"studio","smiley","Microsoft YaHei UI"};
        var lang=XmlLanguage.GetLanguage("zh-CN");
        foreach(var f in Fonts.SystemFontFamilies){
            string name;
            if(!f.FamilyNames.TryGetValue(lang,out name))continue;
            if(name.Length>32||name.StartsWith("@")||name.StartsWith("微软雅黑")||!name.Any(c=>c>=0x4e00&&c<=0x9fff))continue;
            if(!names.Contains(name))names.Add(name);
        }
        return names;
    }
    internal static string Label(string key){
        if(key=="studio")return "默认搭配 · 得意黑 + 微软雅黑";
        if(key=="smiley")return "得意黑";
        if(key=="Microsoft YaHei UI")return "微软雅黑";
        return key;
    }
    internal static void Apply(string key){
        Key=key;
        Body=key=="studio"||key=="Microsoft YaHei UI"?Yahei:key=="smiley"?Display:new FontFamily(key+", Microsoft YaHei UI");
        Headline=key=="studio"?Display:Body;
    }
    internal static void Save(string key){
        Directory.CreateDirectory(Path.GetDirectoryName(Preference));
        File.WriteAllText(Preference,key);
        last=File.GetLastWriteTimeUtc(Preference);
        Apply(key);
    }
    internal static bool Read(){
        try{
            var modified=File.GetLastWriteTimeUtc(Preference);
            if(modified==last)return false;
            string key=File.Exists(Preference)?File.ReadAllText(Preference).Trim():"studio";
            if(key.Length==0||key.Length>64||key.IndexOfAny(new[]{'#','/',':','\\',','})>=0)key="studio";
            last=modified;
            if(key==Key)return false;
            Apply(key);return true;
        }catch(Exception){return false;}
    }
}

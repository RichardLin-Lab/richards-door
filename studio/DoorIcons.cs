using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
internal static class DoorIcons {
    static Brush B(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));}
    static Color C(string hex){return ((SolidColorBrush)B(hex)).Color;}
    static void Shape(DrawingContext d,string color,string path){d.DrawGeometry(B(color),null,Geometry.Parse(path));}
    static void Circle(DrawingContext d,string color,double x,double y,double r){
        d.DrawEllipse(B(color),null,new Point(x,y),r,r);
    }
    static void Art(DrawingContext d,int id){
        string[] a={"243695","FC5444","FFF446","512A8B","173E3D","52E3EA","8377FF","222268","171320","FFCE75","261C19"};
        string[] b={"0A0D30","B80D30","F4AB12","221041","081823","2689DD","3030C8","1B093B","341570","FC853C","050508"};
        d.DrawRoundedRectangle(new LinearGradientBrush(C(a[id]),C(b[id]),54),null,new Rect(1,1,98,98),24,24);
        switch(id){
            case 10:
                d.PushTransform(new RotateTransform(-14,50,50));
                Circle(d,"B55D28",50,50,31);
                Circle(d,"F7AD63",50,50,28);
                Circle(d,"FFEDD1",50,50,25);
                Circle(d,"0B090A",50,50,21);
                Shape(d,"F09542","M3,55 Q24,51 27,38 Q24,52 36,51 L71,51 Q80,50 74,34 Q79,51 97,51 Q65,65 3,55Z");
                Shape(d,"FFF3D7","M3,55 Q21,52 29,48 C30,57 70,54 72,45 Q78,51 97,51 Q64,61 3,55Z");
                d.Pop();break;
            case 0:
                d.DrawEllipse(null,new Pen(new LinearGradientBrush(C("FFFFFF"),C("20EAF3"),90),9),new Point(48,53),28,28);
                Shape(d,"65F6FF","M9,82 L60,37 51,56 78,43Z");
                Shape(d,"FFFFFF","M75,9 Q75,26 94,28 Q76,29 75,47 Q73,30 56,28 Q73,26 75,9Z");
                break;
            case 1:
                Circle(d,"FFB646",50,48,33);
                Shape(d,"28141B","M10,22 Q50,32 90,22 L85,34 17,34Z M15,41H85V48H15Z M25,35H36L32,83H20Z M64,35H75L80,83H68Z");
                Shape(d,"FFF0DC","M42,49H58V76L30,88 42,73Z");
                break;
            case 2:
                Shape(d,"14151F","M10,68 32,23 80,23 90,37 69,58 77,78 57,78 48,48 65,48 71,37 43,37 24,78 6,78Z");
                Shape(d,"FAFFEA","M24,42H9L16,28H31Z");
                break;
            case 3:
                Shape(d,"74F5F9","M16,82V36H25V27H34V18H66V27H75V36H84V82H69V40H61V31H39V40H31V82Z");
                Shape(d,"FF94DC","M35,55V46H46V54H54V46H65V62H58V69H52V75H47V69H41V62H35Z");break;
            case 4:
                d.DrawEllipse(null,new Pen(B("F0BF77"),3),new Point(50,50),32,32);
                Shape(d,"FFD89F","M50,5 60,39 89,50 60,59 50,95 40,59 11,50 40,39Z");
                Shape(d,"075358","M50,27 59,50 50,72 41,50Z");Circle(d,"FFF7DA",50,50,5);break;
            case 5:
                Circle(d,"FFE282",67,32,17);
                Shape(d,"FFFFFF","M14,30 90,18 55,84 45,56 78,28 37,51Z");
                Shape(d,"B7F5F5","M37,51 37,74 46,57 78,28Z");
                Shape(d,"FFF5D4","M9,65H29L26,71H7Z M14,77H32L29,83H12Z");break;
            case 6:
                Shape(d,"F4FAFF","M13,63 35,18 72,18 91,45 70,85 31,85Z");
                Shape(d,"76F5F0","M13,63 35,18 52,46 31,85Z");
                Shape(d,"B7B6FF","M52,46 72,18 91,45 70,85Z");
                Shape(d,"5142CB","M33,63 49,35 65,63Z");break;
            case 7:
                d.DrawEllipse(new LinearGradientBrush(C("FFF78A"),C("FF218F"),90),null,new Point(50,48),34,34);
                for(int k=0;k<5;k++)d.DrawRectangle(B("231046"),null,new Rect(11,46+k*8,78,2+k));
                Shape(d,"8DFDFC","M19,85 50,42 81,85 67,85 50,59 33,85Z");break;
            case 8:
                Shape(d,"AF88FF","M8,41 29,46 80,10 64,46 92,37 33,90 45,58 19,73Z");
                Shape(d,"FFFFFF","M9,10 51,34 91,17 65,50 83,70 47,59 10,84 35,50Z");
                Circle(d,"18122A",50,48,10);Circle(d,"C9FC33",50,48,5);break;
            case 9:
                Shape(d,"FFFBDB","M13,58 L17,19 39,32 Q50,29 61,32 L83,19 87,58 Q89,82 50,84 Q11,82 13,58Z");
                Circle(d,"462229",34,56,5);Circle(d,"462229",66,56,5);
                Shape(d,"FF9774","M44,60H56L50,66Z");break;
        }
    }
    static byte[] Png(int id,int n){
        var v=new DrawingVisual();
        using(var d=v.RenderOpen()){d.PushTransform(new ScaleTransform(n/100.0,n/100.0));Art(d,id);d.Pop();}
        var b=new RenderTargetBitmap(n,n,96,96,PixelFormats.Pbgra32);b.Render(v);
        var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(b));
        using(var m=new MemoryStream()){e.Save(m);return m.ToArray();}
    }
    [STAThread]public static void Main(string[] args){
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        for(int id=0;id<11;id++){
            string name=Path.Combine(args[0],"mark"+id);
            var list=new System.Collections.Generic.List<byte[]>();
            using(var w=new BinaryWriter(File.Create(name+".ico"))){
                w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);
                int pos=6+16*sizes.Length;
                foreach(int n in sizes){
                    var bytes=Png(id,n);list.Add(bytes);w.Write((byte)n);w.Write((byte)n);
                    w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(bytes.Length);w.Write(pos);pos+=bytes.Length;
                }
                foreach(var bytes in list)w.Write(bytes);
            }
            File.WriteAllBytes(name+".png",list[list.Count-1]);
        }
    }
}

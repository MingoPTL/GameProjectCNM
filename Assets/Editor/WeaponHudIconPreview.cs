using System.IO;
using UnityEditor;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class WeaponHudIconPreview
    {
        [MenuItem("Forest Survival/UI/Export Weapon Icon Preview")]
        public static void Export()
        {
            const int width=640, height=280;
            var preview=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                var pixels=new Color[width*height];
                for(int i=0;i<pixels.Length;i++) pixels[i]=new Color(.055f,.06f,.065f);
                for(int row=0;row<3;row++) for(int column=0;column<3;column++)
                {
                    int left=24+column*208, top=20+row*84;
                    Color edge=row==0?BloodwoodUI.Amber:BloodwoodUI.Brass;
                    for(int y=0;y<72;y++) for(int x=0;x<176;x++)
                        pixels[(height-1-top-y)*width+left+x]=(x==0||y==0||x==175||y==71)?edge:BloodwoodUI.Ink;
                    var texture=WeaponHudIcons.GetTexture((WeaponHudIcons.Kind)column);
                    int w=row==2?108:144, h=w*3/8;
                    int startX=left+(176-w)/2, startY=top+(72-h)/2;
                    Color tint=row==1?BloodwoodUI.Brass:BloodwoodUI.Ivory;
                    for(int y=0;y<h;y++) for(int x=0;x<w;x++)
                    {
                        Color source=texture.GetPixelBilinear((x+.5f)/w,1-(y+.5f)/h);
                        int index=(height-1-startY-y)*width+startX+x;
                        pixels[index]=Color.Lerp(pixels[index],source*tint,source.a*tint.a);
                    }
                }
                preview.SetPixels(pixels);preview.Apply();
                Directory.CreateDirectory("Logs/HudIcons");
                File.WriteAllBytes("Logs/HudIcons/weapon-icons.png",preview.EncodeToPNG());
                Debug.Log("HUD_ICON_PREVIEW_EXPORTED: AKM, Beretta, butterfly knife; equipped, holstered, small HUD.");
            }
            finally { Object.DestroyImmediate(preview); }
        }
    }
}

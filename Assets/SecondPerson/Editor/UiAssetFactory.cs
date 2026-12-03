using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
namespace SecondPerson.EditorTools
{
    internal static class UiAssetFactory
    {
        const string Folder="Assets/SecondPerson/Generated/UI";
        internal static TMP_FontAsset FontAsset(Font source)
        {
            Directory.CreateDirectory(Folder);
            const string path=Folder+"/SecondPersonSansSC-SDF.asset";
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if(font) return font;
            if(!TMP_Settings.instance) throw new InvalidOperationException("请先完成 TMP Essential Resources 导入，再更新界面。");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            font=TMP_FontAsset.CreateFontAsset(source,64,7,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
            if(!font) throw new InvalidOperationException("Cannot create the Chinese SDF font.");
            font.name="SecondPerson Sans SC SDF";
            AssetDatabase.CreateAsset(font,path);
            font.material.name="SecondPerson Sans SC SDF Material";
            AssetDatabase.AddObjectToAsset(font.material,font);
            foreach(var texture in font.atlasTextures) if(texture && !AssetDatabase.Contains(texture)) AssetDatabase.AddObjectToAsset(texture,font);
            var content=string.Concat(Directory.GetFiles("Assets/SecondPerson/Runtime","*.cs",SearchOption.AllDirectories).Select(File.ReadAllText));
            string characters=new string(content.Where(c=>!char.IsControl(c)).Concat("第二人称第一章签字材料研究室物件检视拖动旋转滚轮缩放重置视角返回研究时段样本记录选择确认操作已保存↑↓0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz").Distinct().ToArray());
            string missing; font.TryAddCharacters(characters,out missing);
            foreach(var texture in font.atlasTextures) if(texture && !AssetDatabase.Contains(texture)) AssetDatabase.AddObjectToAsset(texture,font);
            EditorUtility.SetDirty(font); AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Evidence/UI"); File.WriteAllText("Evidence/UI/sdf-font-coverage.txt","Requested: "+characters.Length+"\nMissing: "+(missing??""));
            return font;
        }
        internal static Sprite Round()
        {
            return TextureSprite("RoundPanel",64,64,true,(x,y)=>
            {
                float px=Mathf.Abs(x-31.5f)-19.5f, py=Mathf.Abs(y-31.5f)-19.5f;
                float d=new Vector2(Mathf.Max(px,0),Mathf.Max(py,0)).magnitude-12;
                return new Color(1,1,1,Mathf.Clamp01(.5f-d));
            });
        }
        internal static Sprite TitleGradient()
        {
            return TextureSprite("TitleShade",256,8,false,(x,y)=>new Color(.027f,.055f,.075f,Mathf.Lerp(.98f,0,Mathf.SmoothStep(0,1,Mathf.InverseLerp(80,245,x)))));
        }
        static Sprite TextureSprite(string name,int width,int height,bool border,Func<int,int,Color> sample)
        {
            Directory.CreateDirectory(Folder); string path=Folder+"/"+name+".png";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path); if(sprite) return sprite;
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
            for(int y=0;y<height;y++) for(int x=0;x<width;x++) texture.SetPixel(x,y,sample(x,y));
            texture.Apply(); File.WriteAllBytes(path,texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path); importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true; importer.mipmapEnabled=false; importer.textureCompression=TextureImporterCompression.Uncompressed; importer.spritePixelsPerUnit=100;
            if(border) importer.spriteBorder=new Vector4(16,16,16,16);
            importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
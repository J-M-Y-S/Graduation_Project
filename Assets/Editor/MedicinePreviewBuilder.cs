using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MedicinePreviewBuilder
{
    const string Folder = "Assets/Prefabs/Medicine/";
    const string Stand = "Medicine Preview";
    static readonly string[] Names = { "01_复方丹参片", "02_板蓝根片", "03_穿心莲片", "04_牛黄解毒片" };
    static readonly Color32[] Colors = {
        new Color32(151,49,34,255), new Color32(126,192,222,255),
        new Color32(76,148,88,255), new Color32(182,128,52,255),
        new Color32(103,57,34,255), new Color32(113,75,44,255), new Color32(98,78,60,255)
    };

    // 轮廓由下表面旋转至上表面。尺寸为预览估值，单位毫米。
    static Mesh Shape(string id, int type, float radius, float height, bool core)
    {
        int segments = core ? 36 : 56;
        float crown = core ? .86f : new[]{.75f,.56f,.82f,.96f}[type];
        float bevel = core ? .08f : new[]{.09f,.18f,.075f,.045f}[type];
        var profile = new List<Vector2> { new Vector2(0,1), new Vector2(.45f,Mathf.Lerp(1,crown,.2f)),
            new Vector2(.76f,Mathf.Lerp(1,crown,.58f)), new Vector2(1-bevel,crown),
            new Vector2(1-bevel*.28f,crown*.87f), new Vector2(1,crown*.62f) };
        if(core) profile.RemoveAt(1);
        var rings = profile.Select(v=>new Vector2(v.x,-v.y)).Concat(profile.AsEnumerable().Reverse()).ToArray();
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        for(int j=0;j<rings.Length;j++)
        for(int i=0;i<segments;i++)
        {
            float a = 2*Mathf.PI*i/segments;
            float r = rings[j].x*radius;
            vertices.Add(new Vector3(r*Mathf.Cos(a),rings[j].y*height*.5f,r*Mathf.Sin(a)));
            if(j==0) continue;
            int p=(j-1)*segments+i, q=(j-1)*segments+(i+1)%segments;
            if(j>1) indices.AddRange(new[]{p,p+segments,q});
            if(j<rings.Length-1) indices.AddRange(new[]{q,p+segments,q+segments});
        }
        // FBX 使用厘米。沿片面投影并在片缘展开，避免极点收缩。
        string path=Folder+id+".fbx";
        string F(float v)=>v.ToString("G8",CultureInfo.InvariantCulture);
        var xyz=vertices.SelectMany(v=>new[]{F(v.x*.1f),F(v.y*.1f),F(v.z*.1f)});
        // 片面使用平面投影，侧壁单独圆柱展开，防止药粉纹理纵向拉伸。
        var uv=new List<string>();
        for(int t=0;t<indices.Count;t+=3)
        {
            int band=Mathf.Min(indices[t],indices[t+1],indices[t+2])/segments;
            bool side=Mathf.Abs(band-(rings.Length/2-1))<=1;
            bool seam=indices[t]%segments==segments-1 || indices[t+1]%segments==segments-1 || indices[t+2]%segments==segments-1;
            for(int corner=0;corner<3;corner++)
            {
                int index=indices[t+corner], angle=index%segments;
                if(seam && angle==0) angle=segments;
                var v=vertices[index];
                uv.Add(F(side?3f*angle/segments:.5f+.47f*v.x/radius));
                uv.Add(F(.5f+.47f*(side?v.y:v.z)/radius));
            }
        }
        string ArrayData(string name,IEnumerable<string> values){
            var data=values.ToArray();
            return name+": *"+data.Length+" {\n a: "+string.Join(",",data)+"\n}\n";
        }
        File.WriteAllText(path, @"; FBX 7.4.0 project file
FBXHeaderExtension: {
 FBXHeaderVersion: 1003
 FBXVersion: 7400
}
GlobalSettings: {
 Version: 1000
 Properties70: {
 P: ""UnitScaleFactor"", ""double"", ""Number"", """",1
 }
}
Definitions: {
 Version: 100
 Count: 2
 ObjectType: ""Model"" {
 Count: 1
 }
 ObjectType: ""Geometry"" {
 Count: 1
 }
}
Objects: {
 Geometry: 1001, ""Geometry::Tablet"", ""Mesh"" {
 "+ArrayData("Vertices",xyz)+ArrayData("PolygonVertexIndex",indices.Select((v,i)=>(i%3==2? -1-v:v).ToString()))+@"
 GeometryVersion: 124
 LayerElementUV: 0 {
 Version: 101
 Name: ""UVMap""
 MappingInformationType: ""ByPolygonVertex""
 ReferenceInformationType: ""Direct""
 "+ArrayData("UV",uv)+@"
 }
 Layer: 0 {
 Version: 100
 LayerElement: {
 Type: ""LayerElementUV""
 TypedIndex: 0
 }
 }
 }
 Model: 1002, ""Model::Tablet"", ""Mesh"" {
 Version: 232
 Properties70: {
 P: ""Lcl Scaling"", ""Lcl Scaling"", """", ""A"",1,1,1
 }
 Shading: T
 Culling: ""CullingOff""
 }
}
Connections: {
 C: ""OO"",1001,1002
 C: ""OO"",1002,0
}
");
        AssetDatabase.ImportAsset(path);
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.importNormals=ModelImporterNormals.Calculate;
        importer.normalSmoothingAngle=180;
        importer.weldVertices=true;
        importer.materialImportMode=ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh || mesh.uv.Length==0 || Mathf.Abs(mesh.bounds.size.x-radius*.002f)>.0001f)
            throw new System.Exception("Check FBX "+path+" "+mesh?.bounds.size.ToString("F5"));
        return mesh;
    }

    // 同一组高度场用于药粉颗粒、微孔与着色。薄膜衣和糖衣减少凹凸强度。
    static Texture2D Texture(string id,bool normal)
    {
        const int size=1024;
        var pixels=new Color32[size*size];
        var random=new System.Random(1024);
        for(int i=0;i<pixels.Length;i++)
        {
            float x=i%size,y=i/size;
            float grain=(float)random.NextDouble()-.5f;
            float powder=Mathf.PerlinNoise(x*.24f,y*.24f)-.5f;
            float pore=Mathf.Max(0,Mathf.PerlinNoise(x*.34f+65,y*.34f)-.69f);
            float h=.72f+grain*.19f+powder*.42f-pore*2.6f;
            pixels[i]=new Color(h,h,h);
        }
        var tex=new Texture2D(size,size,TextureFormat.RGB24,false);
        tex.SetPixels32(pixels);
        string path=Folder+id+".png";
        File.WriteAllBytes(path,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        if(normal){
            imp.textureType=TextureImporterType.NormalMap;
            imp.convertToNormalmap=true;
            imp.heightmapScale=.065f;
        }
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material Finish(string id,Color color,float gloss,Texture2D bump=null,float strength=0,Texture2D powder=null)
    {
        string path=Folder+id+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat,path);
        }
        mat.SetColor("_BaseColor",color);
        mat.SetFloat("_Smoothness",gloss);
        mat.SetTexture("_BaseMap",powder);
        if(bump){
            mat.SetTexture("_BumpMap",bump);
            mat.SetFloat("_BumpScale",strength);
            mat.EnableKeyword("_NORMALMAP");
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    [MenuItem("Tools/Medicine/Build SampleScene Preview")]
    public static void Build()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.path!="Assets/Scenes/SampleScene.unity" || scene.isDirty || Application.isPlaying)
            throw new System.Exception("Open a saved SampleScene in Edit Mode.");
        if(!AssetDatabase.IsValidFolder("Assets/Prefabs/Medicine"))
            AssetDatabase.CreateFolder("Assets/Prefabs","Medicine");
        var bump=Texture("Micropores",true);
        var grain=Texture("Powder",false);
        var prefabs=new GameObject[4];
        float[] heights={4.2f,5.2f,3.6f,4.6f};
        for(int i=0;i<4;i++)
        {
            var root=new GameObject(Names[i]);
            try{
                for(int layer=0;layer<(i==3?1:2);layer++)
                {
                    bool core=layer==1, rough=core||i==3;
                    string part=rough?"Core":i==1?"SugarCoat":"FilmCoat";
                    string id=Names[i]+"_"+part;
                    var child=new GameObject(part);
                    child.transform.SetParent(root.transform,false);
                    float radius=new[]{5.3f,5.8f,4.9f,6.5f}[i];
                    child.AddComponent<MeshFilter>().sharedMesh=Shape(id,i,radius*(core?(i==1?.8f:.92f):1),
                        heights[i]*(core?(i==1?.65f:.82f):1),core);
                    child.AddComponent<MeshRenderer>().sharedMaterial=Finish(id,Colors[core?4+i:i],
                        rough?.16f:i==1?.63f:.42f,bump,rough?.52f:i==1?.035f:.12f,rough?grain:null);
                }
                prefabs[i]=PrefabUtility.SaveAsPrefabAsset(root,Folder+Names[i]+".prefab");
            }finally{Object.DestroyImmediate(root);}
        }
        var old=GameObject.Find(Stand);
        if(old) Object.DestroyImmediate(old);
        var group=new GameObject(Stand);
        group.transform.position=new Vector3(40,1,0);
        var board=GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name="Display Base";
        Object.DestroyImmediate(board.GetComponent<Collider>());
        board.transform.SetParent(group.transform,false);
        board.transform.localScale=new Vector3(7.4f,.11f,3.4f);
        board.transform.localPosition=Vector3.down*.055f;
        board.GetComponent<Renderer>().sharedMaterial=Finish("DisplayBase",new Color32(168,188,184,255),.24f);
        for(int i=0;i<4;i++)
        {
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[i],group.transform);
            obj.transform.localScale=Vector3.one*100;
            obj.transform.localPosition=new Vector3((i-1.5f)*1.65f,heights[i]*.05f,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        if(SceneView.lastActiveSceneView)
            SceneView.lastActiveSceneView.LookAtDirect(group.transform.position+Vector3.up*.19f,Quaternion.Euler(34,0,0),2.65f);
    }
}

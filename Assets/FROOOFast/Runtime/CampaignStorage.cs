using System;
using System.IO;
using UnityEngine;

namespace FroooFast
{
    public static class CampaignStorage
    {
        public static CampaignProgress Read(string path){
            foreach(string file in new[]{path,path+".bak"})try{
                if(!File.Exists(file))continue;
                string json=File.ReadAllText(file);if(!json.TrimStart().StartsWith("{"))continue;
                var value=JsonUtility.FromJson<CampaignProgress>(json);if(value!=null){value.Normalize();return value;}
            }catch(Exception){ }
            return new CampaignProgress();
        }
        public static void Write(string path,CampaignProgress value){
            string temporary=path+".tmp";File.WriteAllText(temporary,JsonUtility.ToJson(value,true));
            if(File.Exists(path))File.Replace(temporary,path,path+".bak");else File.Move(temporary,path);
        }
    }
}

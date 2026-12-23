using System;
using System.IO;
using UnityEngine;

namespace DarkFantasy
{
    public sealed class LocalProgressStore:IProgressStore
    {
        [Serializable] sealed class Envelope
        {
            public int version;
            public string profile,payload,checksum;
        }
        const int Version=1;
        readonly string path,profile;
        bool blocked;
        public LocalProgressStore(string directory,bool development)
        {
            profile=development?"preview":"local";
            path=Path.Combine(directory,"journey-"+profile+".json");
        }
        static string Digest(string data)
        {
            using var hash=System.Security.Cryptography.SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(data)));
        }
        static bool Valid(ProgressRecord r)=>r!=null && r.mana>=0 && r.awakening>=0 &&
            r.diamonds>=0 && r.moonstones>=0 && r.rareTickets>=0 &&
            r.trialTier>=0 && r.trialTier<=4 && r.awakeningTier>=0 && r.awakeningTier<=4 &&
            r.characters!=null && r.characters.TrueForAll(x=>x!=null && x.level>=1 && x.level<=30) &&
            r.purchases!=null && r.skins!=null && r.objectives!=null && r.passes!=null &&
            r.passes.TrueForAll(x=>x!=null && x.level>=0 && x.level<=50 && x.claimed!=null);

        ProgressRecord Read(string file)
        {
            if(!File.Exists(file)) return null;
            try
            {
                string raw=File.ReadAllText(file);
                var box=JsonUtility.FromJson<Envelope>(raw);
                if(box.version>Version) { blocked=true; return null; }
                ProgressRecord record;
                if(box.version==0 && raw.Contains("\"mana\"") && raw.Contains("\"jobId\""))
                    record=JsonUtility.FromJson<ProgressRecord>(raw);
                else
                {
                    if(box.version!=Version || box.profile!=profile || box.payload==null ||
                        box.checksum!=Digest(profile+box.payload)) return null;
                    record=JsonUtility.FromJson<ProgressRecord>(box.payload);
                }
                record?.Upgrade();
                return Valid(record)?record:null;
            }
            catch(Exception ex) { Debug.LogWarning("진행 기록 확인 실패 "+ex.Message); return null; }
        }
        public ProgressRecord Load()
        {
            var data=Read(path)??Read(path+".bak");
            if(data==null && (File.Exists(path)||File.Exists(path+".bak"))) blocked=true;
            if(blocked) Debug.LogError("진행 기록을 보호하기 위해 저장을 중단했습니다. 버전과 백업을 확인하세요.");
            return data??new ProgressRecord();
        }
        public void Save(ProgressRecord record)
        {
            if(blocked || !Valid(record)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string payload=JsonUtility.ToJson(record);
                var box=new Envelope{version=Version,profile=profile,payload=payload,checksum=Digest(profile+payload)};
                string temp=path+".tmp";
                File.WriteAllText(temp,JsonUtility.ToJson(box));
                if(Read(temp)==null) throw new IOException("임시 저장 검증 실패");
                bool good=Read(path)!=null;
                if(blocked) return;
                if(!File.Exists(path)) File.Move(temp,path);
                else File.Replace(temp,path,good?path+".bak":null);
            }
            catch(Exception ex) { Debug.LogError("진행 기록 저장 실패 "+ex.Message); }
        }
    }
}

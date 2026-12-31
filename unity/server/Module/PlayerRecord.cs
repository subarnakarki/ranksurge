using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Ranksurge.Core;

namespace Ranksurge.Server
{
    /// <summary>One player in the database: their progress, and the answers to their latest requests.</summary>
    public sealed class PlayerRecord
    {
        public const int Remembered = 50;

        public PlayerSave progress = Progression.NewSave(storyStart: true);
        public List<Answer> answers = new List<Answer>();

        public sealed class Answer { public string request, reply; }

        /// <summary>The answer already given to this request, or null. A repeat after a lost reply gets it again and changes nothing.</summary>
        public string AnswerTo(string request) => answers.Find(a => a.request == request)?.reply;

        public void Remember(string request, string reply)
        {
            answers.Add(new Answer { request = request, reply = reply });
            if (answers.Count > Remembered) answers.RemoveRange(0, answers.Count - Remembered);
        }

        public string ToJson() => JsonConvert.SerializeObject(this, Json);
        public static PlayerRecord Read(string json) => JsonConvert.DeserializeObject<PlayerRecord>(json, Json);

        /// <summary>Fields only, as Unity's JsonUtility does. Lists are replaced, or the ones a new save starts with would be added to.</summary>
        static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            ContractResolver = new FieldsOnly(),
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        sealed class FieldsOnly : DefaultContractResolver
        {
            protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization how)
            {
                var p = base.CreateProperty(member, how);
                if (member is PropertyInfo) p.Ignored = true;
                return p;
            }
        }
    }
}

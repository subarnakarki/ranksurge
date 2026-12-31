using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Ranksurge.Core;

namespace Ranksurge.Server
{
    /// <summary>One player in the database.</summary>
    public sealed class PlayerRecord
    {
        /// <summary>Phones that can be open at the same time. The one not heard from for longest gives way and must open again.</summary>
        public const int MostSessions = 4;

        public Account account = new Account();
        /// <summary>Goes up with every change.</summary>
        public long version;
        public List<Session> sessions = new List<Session>();

        /// <summary>One start of the game on one phone, with its last request and the answer to it.</summary>
        public sealed class Session { public string id = ""; public int number; public GameReply reply; }
    }

    /// <summary>Text to objects and back. Fields only, as Unity's JsonUtility does. Lists are replaced, or the ones a new object starts with would be added to.</summary>
    public static class Json
    {
        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new FieldsOnly(),
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            DateParseHandling = DateParseHandling.None,
        };

        public static string Write(object o) => JsonConvert.SerializeObject(o, Settings);
        public static T Read<T>(string text) => JsonConvert.DeserializeObject<T>(text, Settings);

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

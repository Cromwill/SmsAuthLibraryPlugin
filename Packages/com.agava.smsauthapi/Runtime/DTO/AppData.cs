using System;
using UnityEngine.Scripting;

namespace SmsAuthAPI.DTO
{
    [Serializable, Preserve]
    public class AppData
    {
        public string app_id;
        public string store_id;
        public string platform;
    }
}

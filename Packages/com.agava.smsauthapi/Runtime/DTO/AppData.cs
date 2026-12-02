using System;
using UnityEngine.Scripting;

namespace SmsAuthAPI.DTO
{
    [Serializable, Preserve]
    public class AppData
    {
        public string app_id { get; set; }
        public string store_id { get; set; }
        public string platform { get; set; }
    }
}

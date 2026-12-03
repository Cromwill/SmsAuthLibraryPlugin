using System;
using UnityEngine.Scripting;

namespace SmsAuthAPI.DTO
{
    [Serializable, Preserve]
    public class UpdateAppInfo
    {
        public string app_id;
        public string store_id;
        public int update_bundle;
        public string store_link;
    }
}

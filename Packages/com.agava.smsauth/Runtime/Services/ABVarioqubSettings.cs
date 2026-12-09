//#if YABBI_AD  || YANDEX_AD 
using Com.Yandex.Varioqub;
//#endif
using System;
using UnityEngine;
using System.Text;
using System.Collections;
using SmsAuthAPI.Program;
using UnityEngine.Scripting;

namespace Agava.Wink
{
    [Preserve, Serializable]
    public class ABVarioqubSettings
    {
        private const int DefaultRewardMinutes = 10;
        private const bool DefaultOvertimeText = true;
        private const int FetchCount = 3;

        [Header("AB Tests")]
        [SerializeField] private bool _redirectScreenABTest = false;
        [field: SerializeField, Space(20)] public int demo_overtime_minutes { get; private set; } = DefaultRewardMinutes;
        [field: SerializeField] public bool over_time_bool { get; private set; } = DefaultOvertimeText;
        [Header("Rewards texts")]
        [SerializeField] private string _defaultOverTimeText  = "и играть ещё {n} минут";
        [SerializeField] private string _defaultAdsShowText  = "Посмотреть рекламу";
        [SerializeField] private string _defaultTurnOffAdText  = "Наслаждайся игрой без рекламы";
        [Header("Redirect screen texts")]
        [SerializeField] private string _defaultRedirectLabel = "Играйте без ограничений";
        [SerializeField] private string _defaultRedirectDescription = "Игра входит в подписку";
        [SerializeField] private string _defaultRedirectButton = "Проверить подписку";

        private AppMetricaInfo _appMetricaInfo;

        public string over_time_text { get; private set; }
        public string ads_show_text { get; private set; }
        public string turn_off_ad_offer_wink_text { get; private set; }
        public string redirect_label { get; private set; }
        public string redirect_description { get; private set; }
        public string redirect_button { get; private set; }

        public IEnumerator Construct(ICoroutine coroutine, AppMetricaInfo appMetricaInfo)
        {
            _appMetricaInfo = appMetricaInfo;
            InstallDefaultValues();

            yield return new WaitUntil(() => SmsAuthApi.Initialized);
            yield return new WaitForSeconds(.5f);

//#if YABBI_AD || YANDEX_AD
            string id = $"appmetrica.{_appMetricaInfo.VarioqubId}";
            var settings = new VarioqubSettings(id);
            settings.Logs = true;
            settings.ThrottleInterval = 60;

            Varioqub.InitVarioqubWithAppMetricaAdapter(settings);
            Varioqub.ActivateConfig();

            yield return RepeatFetch();

            Debug.Log($"VARIOQUB: fetch completed");
            //#endif
        }

        private IEnumerator RepeatFetch()
        {
            bool success = false;
            int fetchCount = 0;
            yield return new WaitForSeconds(.5f);
//#if YABBI_AD || YANDEX_AD
            while (success == false)
            {
                Varioqub.Fetch(
                    onSuccessDelegate: () =>
                    {
                        success = true;
                        Debug.Log($"VARIOQUB: fetch successed");

                        string demo_overtime_minutes = Varioqub.GetString("demo_overtime_minutes", $"{this.demo_overtime_minutes}");
                        string over_time_bool = Varioqub.GetString("over_time_bool", $"{this.over_time_bool}");
                        string over_time_text = Varioqub.GetString("over_time_text", this.over_time_text);
                        string ads_show_text = Varioqub.GetString("ads_show_text", this.ads_show_text);
                        string turn_off_ad_offer_wink_text = Varioqub.GetString("turn_off_ad_offer_wink_text", this.turn_off_ad_offer_wink_text);

                        SetRewardsSettings(demo_overtime_minutes, over_time_bool, over_time_text, ads_show_text, turn_off_ad_offer_wink_text);

                        if(_redirectScreenABTest)
                        {
                            string redirect_label = Varioqub.GetString("redirect_label", $"{this.redirect_label}");
                            string redirect_description = Varioqub.GetString("redirect_description", $"{this.redirect_description}");
                            string redirect_button = Varioqub.GetString("redirect_button", $"{this.redirect_button}");

                            SetRedirectSettings(redirect_label, redirect_description, redirect_button);
                        }
                    },
                    onErrorDelegate: error =>
                    {
                        Debug.Log($"VARIOQUB: fetch Error = {error}!");
                    }
                );

                if (success == false)
                {
                    fetchCount++;

                    if (fetchCount > FetchCount)
                    {
                        Debug.Log($"VARIOQUB: fetch breaked!");
                        success = true;
                    }
                    else
                    {
                        Debug.Log($"VARIOQUB: fetch restarted!");
                        yield return new WaitForSeconds(2f);
                    }
                }
            }
//#endif
        }

        internal void SetRewardsSettings(string demo_overtime_minutes, string over_time_bool, string over_time_text, string ads_show_text, string turn_off_ad_offer_wink_text)
        {
            if (int.TryParse(demo_overtime_minutes, out int rewardMitutes))
                this.demo_overtime_minutes = rewardMitutes;

            if (bool.TryParse(over_time_bool, out bool overtimeText))
                this.over_time_bool = overtimeText;

            if (IsValidString(over_time_text))
            {
                this.over_time_text = over_time_text;
                Debug.Log($"VARIOQUB: string ({over_time_text}) correct.");
            }
            else
            {
                this.over_time_text = _defaultOverTimeText;
                Debug.Log($"VARIOQUB: the string ({over_time_text}) contains invalid characters.");
            }

            if (IsValidString(ads_show_text))
            {
                this.ads_show_text = ads_show_text;
                Debug.Log($"VARIOQUB: string ({ads_show_text}) correct.");
            }
            else
            {
                this.ads_show_text = _defaultAdsShowText;
                Debug.Log($"VARIOQUB: the string ({ads_show_text}) contains invalid characters.");
            }

            if (IsValidString(turn_off_ad_offer_wink_text))
            {
                this.turn_off_ad_offer_wink_text = turn_off_ad_offer_wink_text;
                Debug.Log($"VARIOQUB: string ({turn_off_ad_offer_wink_text}) correct.");
            }
            else
            {
                this.turn_off_ad_offer_wink_text = _defaultTurnOffAdText;
                Debug.Log($"VARIOQUB: the string ({turn_off_ad_offer_wink_text}) contains invalid characters.");
            }

            Debug.Log($"VARIOQUB: get rewards settings, demo_overtime_minutes = {this.demo_overtime_minutes}, over_time_bool = {this.over_time_bool}, over_time_text = {this.over_time_text}, ads_show_text = {this.ads_show_text}, turn_off_ad_offer_wink_text = {this.turn_off_ad_offer_wink_text}");
        }

        internal void SetRedirectSettings(string redirect_label, string redirect_description, string redirect_button)
        {
            if (IsValidString(redirect_label))
            {
                this.redirect_label = redirect_label;
                Debug.Log($"VARIOQUB: string ({redirect_label}) correct.");
            }
            else
            {
                this.redirect_label = _defaultRedirectLabel;
                Debug.Log($"VARIOQUB: the string ({redirect_label}) contains invalid characters.");
            }

            if (IsValidString(redirect_description))
            {
                this.redirect_description = redirect_description;
                Debug.Log($"VARIOQUB: string ({redirect_description}) correct.");
            }
            else
            {
                this.redirect_description = _defaultRedirectDescription;
                Debug.Log($"VARIOQUB: the string ({redirect_description}) contains invalid characters.");
            }

            if (IsValidString(redirect_button))
            {
                this.redirect_button = redirect_button;
                Debug.Log($"VARIOQUB: string ({redirect_button}) correct.");
            }
            else
            {
                this.redirect_button = _defaultRedirectButton;
                Debug.Log($"VARIOQUB: the string ({redirect_button}) contains invalid characters.");
            }

            Debug.Log($"VARIOQUB: get refirect settings, redirect_label = {this.redirect_label}, redirect_description = {this.redirect_description}, redirect_button = {this.redirect_button}");
        }

        internal bool IsValidString(string input)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                string decodedString = Encoding.UTF8.GetString(bytes);
                return input == decodedString;
            }
            catch (Exception ex)
            {
                Debug.Log($"VARIOQUB: encoding exception = {ex}");
                return false;
            }
        }

        internal void InstallDefaultValues()
        {
            over_time_text = _defaultOverTimeText;
            ads_show_text = _defaultAdsShowText;
            turn_off_ad_offer_wink_text = _defaultTurnOffAdText;
            redirect_label = _defaultRedirectLabel;
            redirect_description = _defaultRedirectDescription;
            redirect_button = _defaultRedirectButton;
        }
    }
}

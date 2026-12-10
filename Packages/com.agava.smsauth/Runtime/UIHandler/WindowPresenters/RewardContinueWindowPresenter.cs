using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using SmsAuthAPI.Program;
using UnityEngine.Scripting;
using System.Threading.Tasks;
using System.Collections.Generic;
using KinDzaDzaGames.AdvertisementPlugin;

namespace Agava.Wink
{
    [Preserve]
    internal class RewardContinueWindowPresenter : WindowPresenter
    {
        private const int OneMinute = 60;

        [SerializeField, Min(0)] private float _reloadAdDelay = 2;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private ImagesCarousel _imagesCarousel;
        [Header("Remote rewards data")]
        [SerializeField] private TMP_Text _winkSubsDescription;
        [SerializeField] private string _winkSubsDescriptionPattern = "{0}. {1}";
        [SerializeField] private string _trialPeriodDaysKey = "trial-period-days-text";
        [SerializeField] private string _defaultTrialPeriodDays = "30 дней за 0 руб";
        [SerializeField] private string _winkPriceKey = "wink-price-text";
        [SerializeField] private string _defaultWinkPrice = "Далее 199 р/месяц";
        [SerializeField, Min(0)] private int _defaultTimerGiftMinutes = 10;
        [Header("Reward button")]
        [SerializeField] private Button _rewardDemoTimeButton;
        [SerializeField] private TMP_Text _rewardButtonLabel;
        [SerializeField] private TMP_Text _rewardButtonDiscription;
        [Header("Support button")]
        [SerializeField] private List<XmlConfigText> _xmlConfigTexts;
        [Header("Support button")]
        [SerializeField] private char _wordEndingY;
        [SerializeField] private char _wordEndingI;

        private Dictionary<int, char> _minutWordEndings;
        private ABVarioqubSettings _aBVarioqubSettings;
        private DemoTimer _demoTimer;
        private Color _defaultTextColor;
        private Color _blinkTextColor;
        private Coroutine _reloadAd;

        public bool Initialized { get; private set; } = false;

        public event Action RewardSuccessed;

        public IEnumerator Construct(DemoTimer demoTimer, string storeName, ABVarioqubSettings aBVarioqubSettings)
        {
            _minutWordEndings = new Dictionary<int, char>
            {
                { 1, _wordEndingY }, { 2, _wordEndingI }, { 3, _wordEndingI }, { 4, _wordEndingI }, { 21, _wordEndingY }, { 22, _wordEndingI }, { 23, _wordEndingI }, { 24, _wordEndingI }, { 31, _wordEndingY }, { 32, _wordEndingI }, { 33, _wordEndingI }, { 34, _wordEndingI }
            };

            _demoTimer = demoTimer ?? throw new ArgumentNullException(nameof(demoTimer));
            _aBVarioqubSettings = aBVarioqubSettings ?? throw new ArgumentNullException(nameof(aBVarioqubSettings));

            _defaultTextColor = _blinkTextColor = _rewardButtonLabel.color;
            _blinkTextColor.a = 0.5f;
            DeactivateRewardButton();

            if (string.IsNullOrEmpty(storeName))
                Debug.LogError("Incorrect store name received.");

            yield return new WaitUntil(() => SmsAuthApi.Initialized);

            Task<string> trialTask = RemoteConfig.StringRemoteConfig(_trialPeriodDaysKey, string.Empty);
            yield return new WaitUntil(() => trialTask.IsCompleted);

            Task<string> priceTask = RemoteConfig.StringRemoteConfig(_winkPriceKey, string.Empty);
            yield return new WaitUntil(() => priceTask.IsCompleted);

            _winkSubsDescription.text = string.Format(_winkSubsDescriptionPattern, string.IsNullOrEmpty(trialTask.Result) ? _defaultTrialPeriodDays : trialTask.Result, string.IsNullOrEmpty(priceTask.Result) ? _defaultWinkPrice : priceTask.Result);

            _minutWordEndings.TryGetValue(_aBVarioqubSettings.demo_overtime_minutes, out char ending);

            _rewardButtonLabel.text = _aBVarioqubSettings.ads_show_text;
            _rewardButtonDiscription.text = _aBVarioqubSettings.over_time_text.Replace($"{{{"n"}}}", _aBVarioqubSettings.demo_overtime_minutes.ToString()) + ending;
            _rewardButtonDiscription.gameObject.SetActive(_aBVarioqubSettings.over_time_bool);

            Debug.Log($"Advertisement Plugin: get reward remote, trialResult = {trialTask.Result}, priceResult = {priceTask.Result}, reward minutes = {_aBVarioqubSettings.demo_overtime_minutes}");

            Initialized = true;
        }

        public void ConstructCorousel(CarouselSettings carouselSettings)
        {
            _imagesCarousel.Construct(carouselSettings);
            _xmlConfigTexts.ForEach(t => t.FillText());
        }

        public override void Enable()
        {
            AnalyticsWinkService.SendRewardWindow();
            _imagesCarousel.Enable();
            _rewardDemoTimeButton.onClick.AddListener(ShowReward);
            EnableCanvasGroup(_canvasGroup);

            if (AdvertisementController.Instance == null)
            {
                Debug.LogError("AdvertisementController not constructed!");
                return;
            }

            AdvertisementController.Instance.TryPreloadRewardAD(ActivateRewardButton);
        }

        public override void Disable()
        {
            DisableCanvasGroup(_canvasGroup);
            _rewardDemoTimeButton.onClick.RemoveListener(ShowReward);
            _imagesCarousel.Disable();
            DeactivateRewardButton();
        }

        public void SetRewardText(string text)
        {
            if (string.IsNullOrEmpty(text))
                _rewardButtonDiscription.gameObject.SetActive(false);
            else
                _rewardButtonDiscription.text = string.Format(text, _aBVarioqubSettings.demo_overtime_minutes);
        }

        private void ShowReward()
        {
            AdvertisementController.Instance.ShowReward(AddDemoTime, ReloadReward);
            DeactivateRewardButton();
        }

        private void AddDemoTime()
        {
            _demoTimer.AddDemoTime(_aBVarioqubSettings.demo_overtime_minutes * OneMinute);
            RewardSuccessed?.Invoke();
        }

        private void ActivateRewardButton()
        {
            _rewardDemoTimeButton.interactable = true;
            _rewardButtonLabel.color = _defaultTextColor;
            _rewardButtonDiscription.color = _defaultTextColor;
        }

        private void DeactivateRewardButton()
        {
            _rewardDemoTimeButton.interactable = false;
            _rewardButtonLabel.color = _blinkTextColor;
            _rewardButtonDiscription.color = _blinkTextColor;
        }

        private void ReloadReward()
        {
            _reloadAd ??= StartCoroutine(ReloadAD());

            IEnumerator ReloadAD()
            {
                yield return new WaitForSeconds(_reloadAdDelay);

                AdvertisementController.Instance.TryPreloadRewardAD(ActivateRewardButton);
                _reloadAd = null;
            }
        }
    }
}

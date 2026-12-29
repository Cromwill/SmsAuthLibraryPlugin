using UnityEngine.Scripting;

#if VK_AD
using System.Globalization;
#endif

namespace KinDzaDzaGames.AdvertisementPlugin
{
    [Preserve]
    public abstract class AdvertisementHandler
    {
        protected abstract bool CanLoadAd();
        protected abstract void LoadAd();
        protected abstract bool AdIsLoaded();
        protected abstract void ShowAd();
        protected abstract void DestroyAd();
        protected abstract string GetPlacementName();

#if VK_AD
        protected uint GetSlotId()
        {
            string placementName = GetPlacementName();

            if (uint.TryParse(placementName, NumberStyles.None, CultureInfo.InvariantCulture, out uint slotId))
                return slotId;

            throw new System.FormatException($"VK / myTarget slot ID must be an unsigned integer, but '{placementName}' was received.");
        }
#endif
    }
}

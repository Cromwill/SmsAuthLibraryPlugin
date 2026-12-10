using UnityEngine;
using SmsAuthAPI.Utility;
using UnityEngine.Scripting;
using System.Collections.Generic;

namespace Agava.Wink
{
    [Preserve]
    public class XmlConfigABText : XmlConfigText
    {
        public void FillText(int abIndex)
        {
            string text;

            if (SheetRemoteConfigs.Texts != null)
            {
                if(SheetRemoteConfigs.Texts.Data.TryGetValue($"{XMLKeys.ToString() + abIndex}", out Dictionary<string, string> value))
                {
                    text = value[XMLValues.ToString()].Replace($"{{{LineTransitionPattern}}}", "\n");
                }
                else
                {
                    text = FallbackText.Replace($"{{{LineTransitionPattern}}}", "\n");
                    Debug.Log($"XML TEXT: not found {XMLKeys.ToString() + abIndex} key, used prepared texts for key = {XMLKeys.ToString() + abIndex}, value = {XMLValues}.");
                }
            }
            else
            {
                Debug.Log($"XML TEXT: download remote failed, used prepared texts for key = {XMLKeys.ToString() + abIndex}, value = {XMLValues}.");

                text = FallbackText.Replace($"{{{LineTransitionPattern}}}", "\n");
            }

            ChangeText(text);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace FallSevenRiseEight
{
    /// <summary>
    /// Fall counter (× n plus seven pips) and the rise seal that fills one seventh per fall and glows at seven.
    /// Uses built-in UI Text for the slice; swap to TextMesh Pro once the Japanese font assets exist.
    /// </summary>
    public class FallHUD : MonoBehaviour
    {
        [SerializeField] Text countText;
        [SerializeField] Image[] pips;
        [SerializeField] Sprite pipEmpty;
        [SerializeField] Sprite pipFilled;
        [SerializeField] Image sealFill;
        [SerializeField] GameObject sealGlow;

        public void Configure(Text text, Image[] pipImages, Sprite empty, Sprite filled, Image fill, GameObject glow)
        {
            countText = text; pips = pipImages; pipEmpty = empty; pipFilled = filled; sealFill = fill; sealGlow = glow;
        }

        void Start()
        {
            if (GameState.Instance != null)
            {
                GameState.Instance.FallsChanged += Refresh;
                Refresh(GameState.Instance.Falls);
            }
        }

        void OnDestroy()
        {
            if (GameState.Instance != null) GameState.Instance.FallsChanged -= Refresh;
        }

        void Refresh(int falls)
        {
            if (countText != null) countText.text = "× " + falls;
            if (pips != null)
                for (int i = 0; i < pips.Length; i++)
                    if (pips[i] != null) pips[i].sprite = i < falls ? pipFilled : pipEmpty;
            if (sealFill != null) sealFill.fillAmount = Mathf.Clamp01(falls / (float)GameState.LuckyFalls);
            if (sealGlow != null) sealGlow.SetActive(falls >= GameState.LuckyFalls);
        }
    }
}

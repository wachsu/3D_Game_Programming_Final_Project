using TMPro;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 影廳海報（暫定版）：黑底文字，只顯示片名與影廳編號。之後要換正式海報設計時，換掉 PosterFace 的材質即可。
    /// </summary>
    public class TheaterPosterLightbox : MonoBehaviour
    {
        [SerializeField] private int hallNumber = 1;
        [SerializeField] private string filmTitle = "DUTY CALLS";

        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text hallLabel;

        public int HallNumber => hallNumber;

        private void Awake() => ApplyLabels();

        public void Configure(int number, string title)
        {
            hallNumber = number;
            filmTitle = title;
            ApplyLabels();
        }

        [ContextMenu("Apply Labels")]
        public void ApplyLabels()
        {
            if (titleLabel != null) titleLabel.text = filmTitle;
            if (hallLabel != null) hallLabel.text = $"HALL {hallNumber}";
        }
    }
}

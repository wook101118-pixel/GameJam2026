using System;
using TMPro;
using UnityEngine;

public class Counts : MonoBehaviour
{
        [SerializeField] private TextMeshProUGUI counts;

        private void Update()
        { 
                SetText(10000000);
        }

        private void SetText(int value)
        {
                counts.text = value.ToString();
                if (value >= 1000)
                {
                        counts.text = $"{value / 1000}k";
                }
                if (value >= 1000000)
                {
                        counts.text = $"{value / 1000000}m";
                }
                if (value >= 1000000000)
                {
                        counts.text = $"{value / 1000000000}b";
                }
        }
}

using UnityEngine;

    public class AntCountUI : MonoBehaviour
    {
        [SerializeField] private GameObject allAntCountPanel;
        [SerializeField] private GameObject allAngCount;
        [SerializeField] private Transform button;
        
        private bool isZoomIn = false;
        
        private void ZoomIn()
        {
            allAntCountPanel.SetActive(true);
            allAngCount.SetActive(false);
            button.rotation = Quaternion.Euler(0, 0, 0);
        }
        private void ZoomOut()
        {
            allAntCountPanel.SetActive(false);
            allAngCount.SetActive(true);
            button.rotation = Quaternion.Euler(0, 0, 60);
        }

        public void Change()
        {
            isZoomIn = !isZoomIn;
            if (isZoomIn)
                ZoomIn();
            if(!isZoomIn)
                ZoomOut();
        }
    }

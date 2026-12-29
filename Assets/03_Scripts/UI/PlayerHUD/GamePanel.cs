using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

    public class GamePanel : MonoBehaviour,IPointerEnterHandler
    {
        [SerializeField] private GameObject gamePanel;

        private bool isOpen = false;
        public bool OpenOnHover { get; set; } = true;

        private void OnPanel()
        {
            gamePanel.SetActive(true);
        }
        private void OffPanel()
        {
            gamePanel.SetActive(false);
        }

        public void Change()
        {
            if(Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                isOpen = !isOpen;
            if(isOpen)
                OnPanel();
            if(!isOpen)
                OffPanel();
            }
        }

        private void Update()
        {
            Change();
        }

        public void Close()
        {
            isOpen = false;
            OffPanel();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!OpenOnHover) return;
            isOpen = true;
            OnPanel();
        }
    }

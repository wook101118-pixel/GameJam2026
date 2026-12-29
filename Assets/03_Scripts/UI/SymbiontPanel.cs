using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A contract button for every symbiont that was found but not contracted yet.
public class SymbiontPanel : MonoBehaviour
{
    [SerializeField, Tooltip("Copied for each symbiont")]
    private Button buttonTemplate;

    private void Start()
    {
        buttonTemplate.gameObject.SetActive(false);
        Colony.Instance.SymbiontFound += AddButton;
    }

    private void AddButton(Symbiont symbiont)
    {
        Button button = Instantiate(buttonTemplate, buttonTemplate.transform.parent);
        button.onClick.AddListener(ColonyAudio.Click);
        button.GetComponentInChildren<TextMeshProUGUI>().text =
            $"{symbiont.DisplayName} 계약 (단백질 {symbiont.ProteinCost})\n{symbiont.EffectText}";
        button.onClick.AddListener(() => symbiont.TryContract());
        symbiont.Contracted += () => Destroy(button.gameObject);
        button.gameObject.SetActive(true);
    }
}

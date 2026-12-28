using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadingScene : MonoBehaviour
{
    [SerializeField]
    private string gameScene = "DevScene(UnderGroundMap)";

    private void Start() => SceneManager.LoadScene(gameScene);
}

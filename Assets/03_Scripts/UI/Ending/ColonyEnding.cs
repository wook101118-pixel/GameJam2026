using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class ColonyEnding : MonoBehaviour
{
    public Camera view;
    public Shader castShader;
    public TMP_Text narration, prompt;
    public CanvasGroup subtitles, curtain;
    [TextArea] public string[] lines =
    {
        "덤불 아래, 단 한 마리의 여왕이 첫 굴을 파던 날을 기억하시나요?",
        "흙 한 알을 옮길 때마다 길이 뻗었고,\n그 길 끝마다 새로운 세대가 태어났습니다.",
        "이제 이 작은 왕국의 행렬을 가로막을 생물은\n땅속 어디에도 남아 있지 않습니다.",
        "하지만 그들도 최상위 포식자 앞에선 점심에 불과합니다."
    };

    private static HashSet<HexCoord> pending;
    private static RenderTexture photograph;
    private Material ground, metal;
    private Mesh casting;
    private Transform earth;
    private float startTime, radius;
    private const float LineSeconds = 4.6f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { pending = null; photograph = null; }

    public static void Begin(UndergroundHexMap map)
    {
        pending = new HashSet<HexCoord>(map.OpenCells);
        var main = Camera.main;
        main.GetComponent<CameraController>().SetSurface(false);
        foreach (var label in FindObjectsByType<ContentLabel>()) label.gameObject.SetActive(false);
        foreach (var canvas in FindObjectsByType<Canvas>()) canvas.enabled = false;

        // Photograph this run, including the player's chambers and the actual excavated walls.
        Bounds frame = Frame(pending);
        var shot = new GameObject("Colony portrait").AddComponent<Camera>();
        shot.enabled = false;
        shot.CopyFrom(main);
        shot.enabled = false;
        shot.orthographic = true;
        shot.nearClipPlane = .1f;
        shot.farClipPlane = 800;
        shot.transform.SetPositionAndRotation(map.transform.position +
            map.transform.rotation * frame.center * map.Spacing + Vector3.up * 400,
            map.transform.rotation * Quaternion.Euler(90, 0, 0));
        photograph = new RenderTexture(2048, 2048, 24, RenderTextureFormat.ARGB32);
        shot.targetTexture = photograph;
        shot.aspect = 1;
        shot.orthographicSize = frame.extents.magnitude * 2f * map.Spacing;
        shot.ResetProjectionMatrix();
        shot.Render();
        shot.targetTexture = null;
        Destroy(shot.gameObject);
        ColonySave.FinishGame();
        Time.timeScale = 1;
        SceneManager.LoadScene("EndingScene");
    }

    private static Bounds Frame(HashSet<HexCoord> cells)
    {
        var frame = new Bounds(Vector3.zero, Vector3.zero);
        foreach (var c in cells) frame.Encapsulate(ColonyCastMesh.Position(c));
        frame.Expand(new Vector3(1.25f, 0, 1.25f));
        return frame;
    }

    private void Start()
    {
        Time.timeScale = 1;
        SoundManager1.Instance.StopAllSFX();
        var cells = pending ?? new HashSet<HexCoord>();
        pending = null;
        // Preview when the artist opens the ending alone in the editor.
        if (cells.Count == 0)
        {
            cells.Add(default);
            for (int i = 0; i < 6; i++)
                for (int j = 1; j <= 6 + i; j++)
                    cells.Add(HexCoord.Direction(i) * j + HexCoord.Direction(i+1) * (j/3));
        }
        var frame = Frame(cells);
        radius = frame.extents.magnitude;
        casting = ColonyCastMesh.Build(cells);
        var body = new GameObject("Metal", typeof(MeshFilter), typeof(MeshRenderer));
        body.transform.SetParent(transform, false);
        body.transform.localPosition = -frame.center;
        body.GetComponent<MeshFilter>().sharedMesh = casting;
        metal = new Material(castShader);
        body.GetComponent<MeshRenderer>().sharedMaterial = metal;

        earth = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
        earth.name = "Colony";
        Destroy(earth.GetComponent<Collider>());
        earth.SetParent(transform, false);
        earth.localRotation = Quaternion.Euler(90,0,0);
        earth.localPosition = Vector3.down * .01f;
        earth.localScale = Vector3.one * (radius * 4);
        ground = new Material(castShader);
        ground.SetFloat("_Ground", 1);
        if (photograph) ground.SetTexture("_Map", photograph);
        earth.GetComponent<MeshRenderer>().sharedMaterial = ground;
        startTime = Time.unscaledTime;
        Render(0);
    }

    private void Update()
    {
        float elapsed = Time.unscaledTime - startTime;
        Render(elapsed);
        var keys = Keyboard.current;
        if (elapsed > lines.Length * LineSeconds + 9 && keys != null &&
            (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame))
            SceneManager.LoadScene(ColonySave.TitleScene);
    }

    private void Render(float elapsed)
    {
        float pour = elapsed - (lines.Length - 1) * LineSeconds;
        float reveal = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6.2f, 8.8f, pour));
        float cool = Mathf.InverseLerp(8, 12, pour);
        float orbit = Mathf.Max(0, pour - 7);
        metal.SetFloat("_Flow", (pour - .8f) / 5);
        metal.SetFloat("_Cool", cool);
        ground.SetFloat("_Fade", reveal);
        if (reveal >= 1) earth.gameObject.SetActive(false);

        float yaw = 14 * Mathf.Sin(orbit * .14f);
        var rotation = Quaternion.Euler(90 - 31 * reveal, yaw, 0);
        float fit = 0;
        var inverse = Quaternion.Inverse(rotation);
        var bounds = casting.bounds;
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var corner = inverse * new Vector3(x * bounds.extents.x, .48f, z * bounds.extents.z);
                fit = Mathf.Max(fit, Mathf.Max(Mathf.Abs(corner.y), Mathf.Abs(corner.x) / view.aspect));
            }
        float intro = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 14));
        view.orthographicSize = fit * Mathf.Lerp(1.42f - .14f * intro, 1.18f, reveal);
        view.transform.SetPositionAndRotation(rotation * new Vector3(0, -view.orthographicSize * .1f, -100), rotation);
        curtain.alpha = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 1.3f));
        int index = Mathf.FloorToInt(elapsed / LineSeconds);
        if (index < lines.Length)
        {
            narration.text = lines[index];
            float phase = elapsed % LineSeconds;
            subtitles.alpha = Mathf.Min(1, Mathf.Min(phase, LineSeconds-phase) / .38f);
        }
        else subtitles.alpha = 0;
        prompt.alpha = Mathf.InverseLerp(13.6f, 15, pour);
    }

    private void OnDestroy()
    {
        if (photograph) { photograph.Release(); Destroy(photograph); photograph = null; }
        if (casting) Destroy(casting);
        if (metal) Destroy(metal);
        if (ground) Destroy(ground);
    }
}

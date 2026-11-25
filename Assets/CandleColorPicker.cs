using UnityEngine;

public sealed class CandleColorPicker : MonoBehaviour
{
    private CandleToggle target;
    private float previousTimeScale;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private Font labelFont;
    private GUIStyle buttonStyle;
    private GUIStyle titleStyle;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        labelFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 24);
    }

    public void BeginSelection(CandleToggle candle)
    {
        if (IsOpen || candle == null || candle.IsLit || !candle.CanInteract(true))
            return;

        target = candle;
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        IsOpen = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Choose(CandleFlameColor color)
    {
        if (!IsOpen)
            return;

        if (target != null && target.isActiveAndEnabled)
            target.LightWithColor(color);
        Cancel();
    }

    public void Cancel()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        target = null;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private void Update()
    {
        if (IsOpen && (target == null || !target.isActiveAndEnabled))
            Cancel();
    }

    private void OnDisable()
    {
        Cancel();
    }

    private void OnDestroy()
    {
        if (labelFont != null)
            Destroy(labelFont);
    }

    private void OnGUI()
    {
        if (!IsOpen)
            return;

        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle { font = labelFont, fontSize = 24, alignment = TextAnchor.MiddleCenter };
            buttonStyle.normal.background = null;
            buttonStyle.hover.background = null;
            buttonStyle.active.background = null;
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.white;
            titleStyle = new GUIStyle(GUI.skin.label) { font = labelFont, fontSize = 28, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = Color.white;
        }

        Color previousColor = GUI.color;
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        float scale = Mathf.Min(Screen.width / 900f, Screen.height / 700f);
        GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f), Quaternion.identity, Vector3.one * scale);
        GUI.Label(new Rect(-200f, -270f, 400f, 50f), "촛불 색 선택", titleStyle);
        DrawButton(new Rect(-80f, -190f, 160f, 90f), "노랑 (기본)", CandleFlameColor.Yellow);
        DrawButton(new Rect(-270f, -45f, 160f, 90f), "보라", CandleFlameColor.Purple);
        DrawButton(new Rect(110f, -45f, 160f, 90f), "빨강", CandleFlameColor.Red);
        DrawButton(new Rect(-80f, 100f, 160f, 90f), "초록", CandleFlameColor.Green);
        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    private void DrawButton(Rect rect, string label, CandleFlameColor color)
    {
        GUI.color = CandleToggle.GetFlameColor(color) * 0.65f;
        GUI.color = new Color(GUI.color.r, GUI.color.g, GUI.color.b, 1f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (GUI.Button(rect, label, buttonStyle))
            Choose(color);
    }
}

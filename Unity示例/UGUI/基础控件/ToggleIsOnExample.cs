using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ToggleIsOnExample : MonoBehaviour
{
    private const string MusicEnabledKey = "MusicEnabled";

    [Header("UI 引用")]
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private TMP_Text stateText;

    private void Awake()
    {
        if (musicToggle == null)
        {
            Debug.LogError("没有给 musicToggle 赋值。", this);
            enabled = false;
            return;
        }

        // 读取保存的设置；第二个参数 1 表示第一次运行时默认开启。
        bool savedState = PlayerPrefs.GetInt(MusicEnabledKey, 1) == 1;

        // 初始化 UI，但不触发 OnValueChanged。
        musicToggle.SetIsOnWithoutNotify(savedState);
        RefreshView(savedState);
    }

    private void OnEnable()
    {
        if (musicToggle != null)
            musicToggle.onValueChanged.AddListener(OnMusicToggleChanged);
    }

    private void OnDisable()
    {
        if (musicToggle != null)
            musicToggle.onValueChanged.RemoveListener(OnMusicToggleChanged);
    }

    // 用户点击 Toggle，或者代码修改 isOn 时调用。
    private void OnMusicToggleChanged(bool isOn)
    {
        RefreshView(isOn);

        // 把 bool 转换为 1/0 保存。
        PlayerPrefs.SetInt(MusicEnabledKey, isOn ? 1 : 0);
        PlayerPrefs.Save();

        // 实际项目可以在这里通知音频管理器。
        Debug.Log("音乐开关状态：" + isOn);
    }

    private void RefreshView(bool isOn)
    {
        if (stateText != null)
            stateText.text = isOn ? "音乐：开启" : "音乐：关闭";
    }

    // 以下方法可以绑定给其他 Button，也可以由其他脚本调用。
    public void TurnOn()
    {
        musicToggle.isOn = true;
    }

    public void TurnOff()
    {
        musicToggle.isOn = false;
    }

    public void ReverseState()
    {
        musicToggle.isOn = !musicToggle.isOn;
    }

    public bool GetCurrentState()
    {
        return musicToggle.isOn;
    }
}

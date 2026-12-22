# Unity 音频系统面试总结

## 1. 核心组件

- `AudioClip`：音频资源；
- `AudioSource`：播放 Clip，控制音量、循环和空间化；
- `AudioListener`：接收场景声音，通常挂在主相机且只保留一个启用；
- `AudioMixer`：对音频分组、混音、加效果并控制总线。

```csharp
[SerializeField] private AudioSource source;
[SerializeField] private AudioClip hitClip;

public void PlayHit()
{
    source.PlayOneShot(hitClip);
}
```

`Play` 播放 AudioSource 当前的 Clip；`PlayOneShot` 适合在同一 AudioSource 上叠加短音效，但共享该 Source 的总体音量和空间设置。

## 2. 2D 与 3D 音频

`Spatial Blend` 控制 2D 与 3D 混合：

- 0：2D，基本不随世界距离和方向变化；
- 1：3D，受距离衰减、声源位置等影响。

3D 音频常见参数：

- Min Distance / Max Distance；
- Volume Rolloff；
- Doppler Level；
- Spread；
- Spatialize。

UI 点击和背景音乐常用 2D；脚步、枪声和环境声常用 3D。

## 3. AudioMixer 的用途

常见分组：

```text
Master
├── Music
├── SFX
├── Voice
└── UI
```

这样可以单独调节音乐、音效和语音，并在 Master 上统一静音或限幅。Snapshot 可以在战斗、暂停、水下等场景之间平滑切换混音状态，也可用于 Ducking，让语音播放时暂时压低背景音乐。

AudioMixer 暴露的音量参数通常使用 dB。把线性滑块转成 dB 时要避免 `Log10(0)`：

```csharp
public void SetMusicVolume(float linearValue)
{
    float safeValue = Mathf.Max(linearValue, 0.0001f);
    float decibels = Mathf.Log10(safeValue) * 20f;
    mixer.SetFloat("MusicVolume", decibels);
}
```

## 4. 音频加载与压缩

AudioClip 常见 Load Type：

- Decompress On Load：加载后解压，播放 CPU 开销较低，但占用更多内存；
- Compressed In Memory：内存中保持压缩，播放时解码；
- Streaming：边读取边播放，适合较长音乐和语音，但有 I/O 与解码开销。

选择原则：短且高频的音效更关注播放延迟和解码成本，长音乐更关注内存。最终应结合压缩格式、平台和 Profiler 测量，而不是机械套用同一设置。

## 5. 音效管理与对象池

一个 AudioSource 的位置和空间参数是共享状态。大量同时存在且来自不同位置的 3D 音效，通常使用 AudioSource 池：

```text
请求音效
→ 从池中取 AudioSource
→ 设置位置、Clip、MixerGroup 和音量
→ 播放
→ 播放完成后归还
```

归还时要重置 Clip、Loop、Pitch、Spatial Blend 和 MixerGroup。循环音效不能只依赖 `clip.length` 自动回收；暂停、Pitch 和流式加载也会影响简单计时。

## 6. 常见性能问题

- 同时播放的 Voice 数量过多；
- 大量 3D 声源进行空间化和混音；
- 短音效使用不合适的 Streaming；
- 长音乐全部解压占用大量内存；
- 每次播放都 Instantiate/Destroy 音频对象；
- 不可听见的循环声源仍长期运行；
- 音频文件采样率、声道数和压缩质量高于实际需求。

可以通过优先级、最大同时播放数量、距离裁剪、AudioSource 池和平台导入设置控制成本。

## 7. 高频面试题

1. AudioClip、AudioSource 和 AudioListener 分别做什么？
2. 为什么通常只启用一个 AudioListener？
3. `Play` 与 `PlayOneShot` 有什么区别？
4. 2D 与 3D 音频如何选择？
5. AudioMixer Group 和 Snapshot 有什么用途？
6. 三种 Load Type 如何选择？
7. 为什么音量滑块不能直接当作 dB？
8. 大量短音效怎样减少创建和销毁开销？

## 面试回答模板

> Unity 音频由 AudioClip、AudioSource、AudioListener 和 AudioMixer 组成。AudioSource 负责播放，Listener 接收场景声音，Mixer 用总线管理 Music、SFX、Voice 等分组并支持 Snapshot。2D 音频适合 UI 和音乐，3D 音频需要处理距离衰减和空间化。短音效与长音乐应按使用场景选择解压、内存压缩或流式加载；大量并发音效要限制 Voice、复用 AudioSource，并在目标平台测量内存、I/O 和解码开销。

## 参考资料

- [Unity AudioSource](https://docs.unity3d.com/ja/current/Manual/AudioSource-overview.html)
- [Unity AudioMixer](https://docs.unity3d.com/cn/2022.3/Manual/AudioMixerOverview.html)

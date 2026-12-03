
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

using HoshinoLabs.IwaSync3.Udon;

// 動画中のタイムスタンプを取得してLapisCastに適用する
// ストリームからタイムスタンプが検出され、かつ ずれがある際には自動リロード

namespace LapisCast {
    public class LapisCastIwaSyncClockConnector : LapisCastClockConnectorBase
    {
        [SerializeField, Space(20)]
        private VideoCore IwaSyncVideoCore; // IwaSync プレイヤー

        // =========================== //

        void Update()
        {

            // Texture Decoader
            if (ReadTimestampEnabled && Utilities.IsValid(IwaSyncVideoCore))
            {
                if (IwaSyncVideoCore.isPlaying)
                {
                    VideoPlayer_PlayingTime += Time.unscaledDeltaTime;

                    // 動画プレイヤーがロード直後のタイミングで読み取らない
                    if (Stream_Unity_DiffTime < 0.0001 && VideoPlayer_PlayingTime < ReadTimestampWait)
                    {
                        return;
                    }

                    if (!IgnoreRTSPStreamTimeSource || (Utilities.IsValid(GetStreamURL()) && !GetStreamURL().ToString().StartsWith("rtsp")))
                    {
                        var mainTexture = IwaSyncVideoCore.texture;
                        if (Time.unscaledTime - LastClockCheckTime > ClockUpdateInterval && Utilities.IsValid(mainTexture))
                        {
                            LastClockCheckTime = Time.unscaledTime;
                            RequestReadTimeDataTexture(mainTexture);
                        }
                    }
                }
                else
                {
                    // 動画プレーヤーが止まったらフォールバックモードにする
                    if(Stream_Unity_DiffTime > 0.0001){
                        RequestFallbackStandaloneTime();
                    }

                    ResetStreamTimeInfo();
                }
            }


            // VideoPlayer Reload Request
            if (AutoVideoPlayerReload && Utilities.IsValid(IwaSyncVideoCore))
            {
                // タイムスタンプにずれが蓄積したときのリロード
                if (IwaSyncVideoCore.isPlaying) {
                    if (StreamTime_Mismatch_Count >= Mathf.Max(ReloadTriggerFailCount, 1))
                    {
                        VideoPlayerReload();
                    }
                }
            }
        }

        private void VideoPlayerReload()
        {
            if(!AutoVideoPlayerReload) return;
            IwaSyncVideoCore.Reload();
            ResetStreamTimeInfo();
        }

        private VRCUrl GetStreamURL()
        {
            return IwaSyncVideoCore.url;
        }
    }
}

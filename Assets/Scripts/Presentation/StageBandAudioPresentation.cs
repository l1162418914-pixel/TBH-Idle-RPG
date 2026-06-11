using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Presentation
{
    /// <summary>
    /// 双轨 BGM：Camp=Lo-fi/Quiet，Map=行军/Normal。可选 Resources/Presentation/camp_loop、map_loop。
    /// </summary>
    public sealed class StageBandAudioPresentation : MonoBehaviour, IStageBandAudioPresentation
    {
        const float MasterVolume = 0.38f;
        const float QuietMapCap = 0.05f;
        const float NormalCampFloor = 0.1f;
        const float CombatMapBoost = 0.18f;

        AudioSource _camp;
        AudioSource _map;
        bool _combatEngaged;
        bool _campUserPaused;
        bool _mapUserPaused;
        float _campVol;
        float _mapVol;

        public string CampTrackLabel =>
            _camp != null && _camp.clip != null ? $"Lo-fi · {_camp.clip.name}" : "Lo-fi";

        public string MapTrackLabel =>
            _map != null && _map.clip != null ? $"行军 · {_map.clip.name}" : "行军";

        public bool IsCampPlaying => _camp != null && _camp.clip != null && !_campUserPaused;
        public bool IsMapPlaying => _map != null && _map.clip != null && !_mapUserPaused;

        void Awake()
        {
            _camp = CreateTrack(transform, "CampTrack");
            _map = CreateTrack(transform, "MapTrack");

            var campClip = Resources.Load<AudioClip>("Presentation/camp_loop");
            var mapClip = Resources.Load<AudioClip>("Presentation/map_loop");
            if (campClip != null)
            {
                _camp.clip = campClip;
                _camp.Play();
                CqStandaloneDiag.Write($"[PresentationAudio] camp_loop={campClip.name} ({campClip.length:F1}s)");
            }
            else
                CqStandaloneDiag.Write("[PresentationAudio] camp_loop missing (Resources/Presentation/camp_loop)");

            if (mapClip != null)
            {
                _map.clip = mapClip;
                _map.Play();
                CqStandaloneDiag.Write($"[PresentationAudio] map_loop={mapClip.name} ({mapClip.length:F1}s)");
            }
            else
                CqStandaloneDiag.Write("[PresentationAudio] map_loop missing (Resources/Presentation/map_loop)");

            _camp.volume = 0f;
            _map.volume = 0f;
        }

        static AudioSource CreateTrack(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            return src;
        }

        void OnDestroy()
        {
            if (_camp != null)
                Destroy(_camp.gameObject);
            if (_map != null)
                Destroy(_map.gameObject);
        }

        public void Sync(in StageBandPresentationSnapshot snapshot)
        {
            ApplyFocusPlaybackPolicy(snapshot.Focus);
            ComputeVolumes(snapshot, out var camp, out var map);
            _campVol = Mathf.MoveTowards(_campVol, camp, Time.deltaTime * 1.8f);
            _mapVol = Mathf.MoveTowards(_mapVol, map, Time.deltaTime * 1.8f);

            if (_camp != null)
                _camp.volume = _campVol;
            if (_map != null)
                _map.volume = _mapVol;
        }

        void ApplyFocusPlaybackPolicy(StageBandFocus focus)
        {
            switch (focus)
            {
                case StageBandFocus.Camp:
                    EnsureCampExclusivePlaying();
                    break;
                case StageBandFocus.Map:
                    EnsureMapExclusivePlaying();
                    break;
            }
        }

        void ComputeVolumes(in StageBandPresentationSnapshot snapshot, out float camp, out float map)
        {
            var share = snapshot.CampShare;
            if (snapshot.IntrusionProfile == AudioIntrusionProfile.Quiet)
            {
                camp = Mathf.Lerp(0.45f, 0.9f, share) * MasterVolume;
                map = QuietMapCap * MasterVolume;
            }
            else
            {
                camp = NormalCampFloor * MasterVolume;
                map = Mathf.Lerp(0.45f, 0.9f, 1f - share) * MasterVolume;
                if (_combatEngaged)
                    map = Mathf.Min(MasterVolume, map + CombatMapBoost);
            }
        }

        public void SetCombatEngaged(bool engaged)
        {
            _combatEngaged = engaged;
            CqStandaloneDiag.Write($"[PresentationAudio] combatEngaged={engaged}");
        }

        public void ToggleCampPlayback()
        {
            if (_camp == null || _camp.clip == null)
                return;

            if (_campUserPaused)
            {
                _campUserPaused = false;
                if (!_camp.isPlaying)
                    _camp.Play();
                else
                    _camp.UnPause();
                PauseMapForExclusivePlayback();
            }
            else
            {
                _campUserPaused = true;
                _camp.Pause();
            }

            CqStandaloneDiag.Write($"[PresentationAudio] campPaused={_campUserPaused}");
        }

        public void ToggleMapPlayback()
        {
            if (_map == null || _map.clip == null)
                return;

            if (_mapUserPaused)
            {
                _mapUserPaused = false;
                if (!_map.isPlaying)
                    _map.Play();
                else
                    _map.UnPause();
                PauseCampForExclusivePlayback();
            }
            else
            {
                _mapUserPaused = true;
                _map.Pause();
            }

            CqStandaloneDiag.Write($"[PresentationAudio] mapPaused={_mapUserPaused}");
        }

        void PauseMapForExclusivePlayback()
        {
            if (_map == null || _map.clip == null)
                return;
            if (_mapUserPaused)
                return;

            _mapUserPaused = true;
            _map.Pause();
            CqStandaloneDiag.Write("[PresentationAudio] map auto-paused by camp");
        }

        void PauseCampForExclusivePlayback()
        {
            if (_camp == null || _camp.clip == null)
                return;
            if (_campUserPaused)
                return;

            _campUserPaused = true;
            _camp.Pause();
            CqStandaloneDiag.Write("[PresentationAudio] camp auto-paused by map");
        }

        void EnsureCampExclusivePlaying()
        {
            if (_camp != null && _camp.clip != null && _campUserPaused)
            {
                _campUserPaused = false;
                if (!_camp.isPlaying)
                    _camp.Play();
                else
                    _camp.UnPause();
                CqStandaloneDiag.Write("[PresentationAudio] camp resumed by focus");
            }

            PauseMapForExclusivePlayback();
        }

        void EnsureMapExclusivePlaying()
        {
            if (_map != null && _map.clip != null && _mapUserPaused)
            {
                _mapUserPaused = false;
                if (!_map.isPlaying)
                    _map.Play();
                else
                    _map.UnPause();
                CqStandaloneDiag.Write("[PresentationAudio] map resumed by focus");
            }

            PauseCampForExclusivePlayback();
        }
    }
}

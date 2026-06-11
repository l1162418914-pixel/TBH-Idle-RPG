using TBH.CQ.Shell;
using UnityEngine;

namespace TBH.CQ.Presentation
{
    /// <summary><see cref="IStageBandAudioPresentation"/> 占位：仅日志，不挂 AudioSource。</summary>
    public sealed class StageBandAudioPresentationStub : MonoBehaviour, IStageBandAudioPresentation
    {
        bool _combatEngaged;
        bool _campPlaying = true;
        bool _mapPlaying = true;

        public string CampTrackLabel => "Lo-fi";
        public string MapTrackLabel => "行军";
        public bool IsCampPlaying => _campPlaying;
        public bool IsMapPlaying => _mapPlaying;

        public void Sync(in StageBandPresentationSnapshot snapshot)
        {
            if (snapshot.Focus == StageBandFocus.Camp)
            {
                _campPlaying = true;
                _mapPlaying = false;
            }
            else if (snapshot.Focus == StageBandFocus.Map)
            {
                _mapPlaying = true;
                _campPlaying = false;
            }

            CqStandaloneDiag.Write(
                $"[PresentationAudio] stub sync focus={snapshot.Focus} intrusion={snapshot.IntrusionProfile} " +
                $"campShare={snapshot.TargetCampShare:F2} (Camp=Lo-fi Quiet / Map=March Normal)");
        }

        public void SetCombatEngaged(bool engaged)
        {
            if (_combatEngaged == engaged)
                return;

            _combatEngaged = engaged;
            CqStandaloneDiag.Write($"[PresentationAudio] stub combatEngaged={engaged}");
        }

        public void ToggleCampPlayback()
        {
            _campPlaying = !_campPlaying;
            if (_campPlaying)
                _mapPlaying = false;
            CqStandaloneDiag.Write($"[PresentationAudio] stub campPlaying={_campPlaying}");
        }

        public void ToggleMapPlayback()
        {
            _mapPlaying = !_mapPlaying;
            if (_mapPlaying)
                _campPlaying = false;
            CqStandaloneDiag.Write($"[PresentationAudio] stub mapPlaying={_mapPlaying}");
        }
    }
}

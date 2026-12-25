using NAudio.CoreAudioApi;

namespace liryc_music.Services
{
    public class AudioService
    {
        private readonly MMDeviceEnumerator _enumerator;
        private MMDevice _device;

        public AudioService()
        {
            _enumerator = new MMDeviceEnumerator();

            _device = _enumerator.GetDefaultAudioEndpoint(
                DataFlow.Render,
                Role.Multimedia);
        }

        public float GetVolume()
        {
            return _device.AudioEndpointVolume.MasterVolumeLevelScalar * 100;
        }

        public void SetVolume(float volume)
        {
            volume = Math.Clamp(volume, 0, 100);

            _device.AudioEndpointVolume.MasterVolumeLevelScalar =
                volume / 100;
        }

        public bool IsMuted()
        {
            return _device.AudioEndpointVolume.Mute;
        }

        public void SetMute(bool muted)
        {
            _device.AudioEndpointVolume.Mute = muted;
        }
    }
}
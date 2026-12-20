using UnityEngine;

// Sits next to the Animator (the "Visual" child) and receives Animation Events.
// The Punch / Die clips call PlaySoundEffect with an AudioClip parameter at the right frame
// (the swing sound plays exactly when the fist moves).
public class AnimationEventReceiver : MonoBehaviour
{
    // Called by an Animation Event (Function: PlaySoundEffect, Parameter: AudioClip).
    public void PlaySoundEffect(AudioClip clip)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(clip);
    }
}

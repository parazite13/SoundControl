using SoundControl.Models;

namespace SoundControl.Abstractions;

public interface ISaveService
{
    SoundControlProfile LoadProfile();
    void SaveProfile(SoundControlProfile profile);
}

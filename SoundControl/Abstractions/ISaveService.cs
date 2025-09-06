using SoundControl.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SoundControl.Abstractions
{
    public interface ISaveService
    {
        SoundControlProfile LoadProfile();
        void SaveProfile(SoundControlProfile profile);
    }
}

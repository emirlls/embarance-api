using System.Collections.Generic;
using System.Threading.Tasks;
using Embarance.Services.Members;

namespace Embarance.Fakes;

/// <summary>Records the welcome mails instead of rendering and sending them.</summary>
public class RecordingMemberMailer : IMemberMailer
{
    public List<MemberWelcome> Sent { get; } = [];

    public Task SendWelcomeAsync(MemberWelcome welcome)
    {
        Sent.Add(welcome);
        return Task.CompletedTask;
    }
}

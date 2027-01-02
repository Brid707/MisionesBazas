using Application.Ports;
using Application.UseCases;

namespace Application.Models
{
    /// <summary>Groups the collaborators required by <see cref="CardSkinUseCase"/>.</summary>
    public sealed class CardSkinDependencyContext
    {
        public IPlayerProfileRepository PlayerProfileRepository { get; init; }

        public IAccountOperationLock AccountOperations { get; init; }

        public IAccountParticipationGuard Participation { get; init; }

        public LastKnownAccountDataRegistry LastKnownAccountData { get; init; }
    }
}

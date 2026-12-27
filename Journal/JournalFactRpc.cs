using System.Collections.Generic;
using Hazel;
using ProjetMogus.Features.Roles;
using Reactor.Networking.Attributes;
using Reactor.Networking.Rpc;

namespace ProjetMogus.Journal;

/// <summary>
/// Message « fait pour le journal » : un joueur rapporte à l'hôte seul ce que lui seul sait.
/// Seul message du mod écrit en classe : l'attribut MethodRpc, employé partout ailleurs, envoie
/// toujours à tous les joueurs. Ici <c>SendTo</c> remet le numéro de l'hôte à l'envoi ciblé du
/// jeu (Reactor 2.5.1 : <c>StartRpcImmediately(…, targetClientId)</c>). Le contenu est réduit au
/// strict nécessaire : voir <see cref="JournalFactRules.Pack"/>.
/// </summary>
[RegisterCustomRpc((uint)ModRpc.JournalFact)]
public sealed class JournalFactRpc : PlayerCustomRpc<ProjetMogusPlugin, Fact>
{
    public JournalFactRpc(ProjetMogusPlugin plugin, uint id)
        : base(plugin, id)
    {
    }

    // Rien n'est traité chez l'envoyeur : l'hôte écrit ses propres faits sans passer par ici.
    public override RpcLocalHandling LocalHandling => RpcLocalHandling.None;

    public override void Write(MessageWriter writer, Fact data)
    {
        foreach (var value in JournalFactRules.Pack(data)) writer.Write(value);
    }

    // Reactor donne ici le message de ce seul fait : tout ce qui reste à lire lui appartient.
    public override Fact Read(MessageReader reader)
    {
        var bytes = new List<byte>(8);
        while (reader.BytesRemaining > 0) bytes.Add(reader.ReadByte());
        return JournalFactRules.Unpack(bytes);
    }

    // Chez l'hôte : le joueur du message est celui qui l'a envoyé. Ailleurs (le message ne
    // devrait pas y arriver), le journal n'est pas ouvert et rien ne se passe.
    public override void Handle(PlayerControl sender, Fact data) => GameJournal.Fact(sender, data);
}

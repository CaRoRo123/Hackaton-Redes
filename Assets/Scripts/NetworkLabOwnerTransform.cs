using Unity.Netcode.Components;

public class NetworkLabOwnerTransform : NetworkTransform
{
    protected override bool OnIsServerAuthoritative() => false;
}

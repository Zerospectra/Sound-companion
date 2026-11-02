using System.Security.Cryptography;

namespace AudioCompanion.Core;

public sealed class RcspAuthentication
{
    private readonly byte[] challenge;
    private bool verifiedPeer,answeredPeer;
    public bool Complete {get;private set;}
    public RcspAuthentication(byte[] challenge)
    {if(challenge.Length!=16)throw new ArgumentException("Challenge must be 16 bytes");this.challenge=challenge.ToArray();}
    public byte[] Start()=>new byte[]{0}.Concat(challenge).ToArray();
    public byte[]? Accept(byte[] message)
    {
        if(message.Length==17&&message[0]==0)
        {
            if(CryptographicOperations.FixedTimeEquals(challenge,message.AsSpan(1)))
                throw new InvalidDataException("The selected Bluetooth service echoed our challenge instead of answering it. It has not authenticated as a companion-control service.");
            answeredPeer=true;return JieliAuth.Respond(message.AsSpan(1));
        }
        if(message.Length==17&&message[0]==1)
        {
            if(!CryptographicOperations.FixedTimeEquals(JieliAuth.Respond(challenge),message))throw new InvalidDataException("RCSP challenge response mismatch");
            verifiedPeer=true;return [2,112,97,115,115];
        }
        if(message.SequenceEqual(new byte[]{2,112,97,115,115})&&verifiedPeer&&answeredPeer){Complete=true;return null;}
        throw new InvalidDataException("RCSP authentication rejected or incomplete");
    }
}

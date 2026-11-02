// One-time mechanical import of constants from Apache-2.0 spacebuds-ctl.
// Run only against work/jl_auth.py downloaded from the credited source.
import fs from 'node:fs';
const source=fs.readFileSync('work/jl_auth.py','utf8');
function table(name){const m=source.match(new RegExp('^'+name+' = (\\[[\\s\\S]*?^\\])','m'));if(!m)throw Error(name);return m[1];}
const code=`// Derived from Desmond123-arch/spacebuds-ctl (Apache-2.0), jl_auth.py.
// Original algorithm: Jieli-Tech/WeChat-Mini-Program-OTA. See THIRD-PARTY-NOTICES.md.
namespace AudioCompanion.Core;
public static class JieliAuth
{
    private static readonly int[][] A = ${table('_A')};
    private static readonly int[] S = ${table('_S')};
    private static readonly int[] I = ${table('_I')};
    private static readonly int[] Key = [6,119,95,135,145,141,212,35,0,93,241,216,207,12,20,43];
    private static readonly int[] Seed = [17,34,51,51,34,17];
    private static readonly int[] Perm = [8,11,12,15,2,1,6,5,10,9,14,13,0,7,4,3];
    private static bool Xa(int k) => k % 4 is 0 or 3;
    private static void Mix(int[] t) { for(int k=0;k<16;k+=2){ var e=((t[k]<<1)+t[k+1])&255;t[k+1]=(t[k]+t[k+1])&255;t[k]=e;} }
    private static int[][] Schedule(int[] key)
    {
        int[][] m=new int[17][];int[] r=new int[17];Array.Copy(key,r,16);
        for(int k=0;k<16;k++) r[16]^=r[k];m[0]=r[..16];
        for(int h=0;h<16;h++){for(int k=0;k<17;k++)r[k]=((r[k]<<3)+(r[k]>>5))&255;
            m[h+1]=new int[16];int s=h+1;for(int c=0;c<16;c++){m[h+1][c]=(r[s]+A[h+1][15-c])&255;s=(s+1)%17;}}
        return m;
    }
    private static void Encrypt(int[] t,int[][] m,bool feed)
    {
        var original=t.ToArray();
        for(int n=0;n<8;n++){
            if(n==2&&feed)for(int k=0;k<16;k++)t[k]=Xa(k)?original[k]^t[k]:(original[k]+t[k])&255;
            for(int k=0;k<16;k++)t[k]=Xa(k)?t[k]^m[2*n][k]:(t[k]+m[2*n][k])&255;
            for(int k=0;k<16;k++)t[k]=Xa(k)?S[t[k]]:I[t[k]];
            for(int k=0;k<16;k++)t[k]=Xa(k)?(t[k]+m[2*n+1][k])&255:t[k]^m[2*n+1][k];
            for(int j=0;j<3;j++){Mix(t);var prev=t.ToArray();for(int k=0;k<16;k++)t[k]=prev[Perm[k]];}Mix(t);
        }
        for(int k=0;k<16;k++)t[k]=Xa(k)?t[k]^m[16][k]:(t[k]+m[16][k])&255;
    }
    public static byte[] Respond(ReadOnlySpan<byte> challenge)
    {
        if(challenge.Length!=16)throw new ArgumentException("Challenge must be 16 bytes");
        var rnd=challenge.ToArray().Select(b=>(int)b).ToArray();var output=rnd.ToArray();Encrypt(output,Schedule(Key),false);
        for(int k=0;k<16;k++)output[k]=((output[k]^rnd[k])+Seed[k%6])&255;
        int[] h=new int[16];int[] constants=[233,229,223,193,179,167,149,131];
        for(int k=0;k<16;k++){bool add=k<8?k%2==0:k%2==1;h[k]=add?(Key[k]+constants[k%8])&255:constants[k%8]^Key[k];}
        Encrypt(output,Schedule(h),true);return new byte[]{1}.Concat(output.Select(v=>(byte)v)).ToArray();
    }
}
`;
fs.writeFileSync('src/AudioCompanion.Core/JieliAuth.cs',code);

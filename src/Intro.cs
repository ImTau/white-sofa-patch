using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace WhiteSofa {
    // This is a single-build delta, not a general Unreal package parser.
    internal static class Intro {
        internal const string Stock = "C9F691EFAA2BD170C5F7629F3B787E70A94F18CF07C01776FC5975FCC65C264F";
        internal const string Ready = "CB9FBFD115371549C2579044F8F34FF3B9ABF9C2425839B5657A37D4EB19DBEE";
        internal const string Game = "8C6AA89277CFAA410C857D59984C183DD3348536FF71550F531F8F98A5A32A47";
        internal static string Hash(byte[] b) {
            using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","");
        }
        static void Require(bool ok) { if(!ok) throw new InvalidDataException("Unsupported or damaged opening map."); }
        static int Get(byte[] b,int i) { return BitConverter.ToInt32(b,i); }
        static void Put(byte[] b,int i,int v) { Buffer.BlockCopy(BitConverter.GetBytes(v),0,b,i,4); }
        internal static byte[] Build(byte[] input) {
            Require(input.Length==20095080 && Hash(input)==Stock);
            // v859, chunk 10, first 128 KiB LZO block. Only this block changes.
            const int rec=117+10*16;
            int chunk=Get(input,rec+8), n=Get(input,chunk+16), start=chunk+16+5*8;
            Require(Get(input,113)==29 && Get(input,rec+4)==603862 && Get(input,chunk+20)==131072);
            byte[] raw=new Decoder(input,start,n).Decode();
            Require(Get(raw,1406)==17 && Encoding.ASCII.GetString(raw,1410,17)=="setres 1280x720f\0");
            for(int i=1410;i<1426;i++) raw[i]=32;
            byte[] block=new Encoder(raw).Encode();
            Require(Hash(new Decoder(block,0,block.Length).Decode())==Hash(raw));
            int delta=block.Length-n;
            var output=new byte[input.Length+delta];
            Buffer.BlockCopy(input,0,output,0,start);
            Buffer.BlockCopy(block,0,output,start,block.Length);
            Buffer.BlockCopy(input,start+n,output,start+block.Length,input.Length-start-n);
            Put(output,chunk+16,block.Length);
            Put(output,chunk+8,Get(input,chunk+8)+delta);
            Put(output,rec+12,Get(input,rec+12)+delta);
            for(int i=11;i<29;i++) {
                int addr=117+i*16+8;
                Put(output,addr,Get(input,addr)+delta);
            }
            Require(Hash(output)==Ready);
            return output;
        }
        sealed class Decoder {
            readonly byte[] src, dst=new byte[131072];
            int i,end,pos,state;
            public Decoder(byte[] bytes,int offset,int count) { src=bytes;i=offset;end=offset+count; }
            int Next() { Require(i<end); return src[i++]; }
            int Distance() { return (Next() | Next()<<8)>>2; }
            int Length(int n,int mask) {
                if(n!=0) return n;
                int v;
                while((v=Next())==0) n+=255;
                return n+v+mask;
            }
            void Copy(int n) {
                Require(n>=0 && i+n<=end && pos+n<=dst.Length);
                Buffer.BlockCopy(src,i,dst,pos,n);
                i+=n;pos+=n;state=Math.Min(4,n);
            }
            public byte[] Decode() {
                if(src[i]>17) Copy(Next()-17);
                while(i<end) {
                    int t=Next(),n,d;
                    if(t<16) {
                        if(state==0){Copy(Length(t,15)+3);continue;}
                        d=1+(t>>2)+(Next()<<2);n=2;
                        if(state==4){d+=2048;n++;}
                    } else if(t>=64) {
                        d=1+((t>>2)&7)+(Next()<<3);n=(t>>5)+1;
                    } else if(t>=32) {
                        n=Length(t&31,31)+2;d=1+Distance();
                    } else {
                        n=Length(t&7,7)+2;d=((t&8)<<11)+Distance();
                        if(d==0){Require(n==3 && i==end && pos==dst.Length);return dst;}
                        d+=16384;
                    }
                    Require(d<=pos && n<=dst.Length-pos);
                    for(int k=0;k<n;k++,pos++) dst[pos]=dst[pos-d];
                    Copy(src[i-2]&3);
                }
                throw new InvalidDataException("Incomplete opening map.");
            }
        }
        sealed class Encoder {
            readonly byte[] raw;
            readonly List<byte> data=new List<byte>();
            int start;
            public Encoder(byte[] b){raw=b;}
            void Extended(int n){
                Require(n>0);
                while(n>255){data.Add(0);n-=255;}
                data.Add((byte)n);
            }
            void Literal(int end){
                int n=end-start;
                if(n==0)return;
                if(data.Count==0 && n<=238)data.Add((byte)(17+n));
                else if(n<=3)data[data.Count-2]|=(byte)n;
                else if(n<=18)data.Add((byte)(n-3));
                else {data.Add(0);Extended(n-18);}
                for(int j=start;j<end;j++)data.Add(raw[j]);
            }
            public byte[] Encode(){
                var last=new Dictionary<int,int>();
                int i=0,prev;
                while(i+4<=raw.Length){
                    int key=Get(raw,i);
                    bool found=last.TryGetValue(key,out prev);
                    last[key]=i;
                    if(!found || i-prev>16384){i++;continue;}
                    int n=4;
                    while(i+n<raw.Length && raw[i+n]==raw[prev+n]) n++;
                    Literal(i);
                    if(n<=33)data.Add((byte)(32|(n-2)));
                    else {data.Add(32);Extended(n-33);}
                    int m=(i-prev-1)<<2;
                    data.Add((byte)(m&255));data.Add((byte)(m>>8));
                    i+=n;start=i;
                }
                Literal(raw.Length);
                data.AddRange(new byte[]{17,0,0});
                return data.ToArray();
            }
        }
    }
}

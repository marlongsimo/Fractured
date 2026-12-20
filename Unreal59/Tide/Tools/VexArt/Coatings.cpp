// VEX • procedural micro-surfaces. Input/output: tightly packed RGBA8 atlases.
// Skin, lips and hair pass through untouched. The pose and team ID maps are external.
#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <string>
#include <vector>

using Pixel = std::array<unsigned char, 4>;
constexpr int width = 2048, height = width;
constexpr int count = width * height;
using Buffer = std::vector<Pixel>;
using Field = std::vector<float>;
constexpr float tau = 6.283185307f;

float hash(int x, int y, int seed = 0) {
    uint32_t n = 0xa2c2aaf1u * x + 0x9e3779b9u * y + 0xc36a173du * (seed+1);
    n = (n^(n>>16)) * 0x7feb352du;
    n = (n^(n>>15)) * 0x846ca68bu;
    return float((n^(n>>16)) >> 8) * (1.f/16777216.f);
}
float smooth(float x) { return x*x*(3-2*x); }
float noise(float x, float y, int seed=0) {
    int u = int(std::floor(x)), v = int(std::floor(y));
    float a=smooth(x-u), b=smooth(y-v);
    auto line = [&](int row){return hash(u,row,seed)*(1-a)+hash(u+1,row,seed)*a;};
    return (1-b)*line(v)+b*line(v+1)-.5f;
}
float sat(float x) { return std::clamp(x,0.f,1.f); }
unsigned char byte(float x) { return static_cast<unsigned char>(std::clamp(x+.5f,0.f,255.f)); }
Pixel rgb(float r,float g,float b) { return {byte(r),byte(g),byte(b),255}; }
Pixel mask(float metal,float smoothness) { return {byte(metal),0,0,byte(smoothness)}; }

Field wear(count,0);
void abrasion(int seed) {
    // Random narrow bundles of scratches. Shallow grooves cut through clear coat first.
    for (int i=0; i<1300; ++i) {
        auto r=[&](int k) {return hash(i,k,seed);};
        float x=r(1)*width,y=r(2)*height, a=tau*r(3), len=7+55*r(4)*r(4);
        for (int j=0; j<1+int(4*r(5)*r(5)); ++j) {
            float angle=a+.11f*r(8+j), dx=std::cos(angle),dy=std::sin(angle);
            float offset=10*r(14+j), opacity=.18f+.65f*r(18+j);
            for (float f=0;f<len;f+=.5f) {
                float jitter=offset+noise(.14f*f,i,j)*.62f;
                float px=x+dx*f+dy*jitter, py=y+dy*f-dx*jitter;
                for(int v=int(py);v<=int(py)+1;++v) for(int u=int(px);u<=int(px)+1;++u) {
                    if(u<0 || v<0 || u>=width || v>=height) continue;
                    float t=opacity*sat(1-std::hypot(u-px,v-py))*(1-std::abs(2*f/len-1));
                    wear[u+v*width]=std::max(wear[u+v*width],t);
                }
            }
        }
    }
}

int main(int argc, char **argv) {
    if(argc!=3) return 2;
    std::string path=argv[1];
    int seed=std::atoi(argv[2]);
    std::array<Buffer,4> maps;
    std::array<std::string,4> names={"BaseColor","Normal","MetalSmooth","Emission"};
    auto transfer = [&](bool write) {
        for(int k=0;k<4;++k) {
            auto f=std::fopen((path+names[k]).c_str(),write?"wb":"rb");
            if(!f) std::exit(3);
            maps[k].resize(count);
            auto n=write?std::fwrite(maps[k].data(),4,count,f):std::fread(maps[k].data(),4,count,f);
            if(std::fclose(f) || n!=count) std::exit(4);
        }
    };
    transfer(false);
    auto &[base,normal,ms,em]=maps;
    abrasion(seed);
    Field depth(count,0.f);
    auto tile=[](int x,int y){return 2*(y/512)+(x/1024);};
    for(int y=0;y<height;++y) for(int x=0;x<width;++x) {
        int i=x+y*width, m=tile(x,y);
        if(m>=5) continue;
        float speck=hash(x,y,seed)-.5f;
        float mist= .74f*noise(x/80.f,y/80.f,seed)+.26f*noise(x/20.f,y/20.f,seed);
        float grain=noise(x/2.f,y/2.f,seed);
        float cut=wear[i]*sat(1.25f+grain);
        float u=.87f*x+.5f*y, v=.87f*y-.5f*x;
        em[i]=rgb(0,0,0);
        if(m==0 || m==1) {
            // Navy painted alloy and warm glazed composite. Broken edges expose primer.
            float bloom=mist*11+grain*5+speck*4;
            if(m==0) {
                float a=bloom+cut*100;
                base[i]=rgb(17+a,42+a,65+a);
                ms[i]=mask(87+cut*158,161+mist*55+grain*14+speck*12-cut*64);
            } else {
                float a=bloom*.83f-cut*96;
                base[i]=rgb(228+a,227+a,216+a);
                ms[i]=mask(5+cut*55,174+mist*31+grain*13+speck*10-cut*54);
            }
            depth[i]=speck*.026f+grain*.061f-cut*.45f;
        } else if(m==2) {
            // Stagger the warp every other weft. Larger tonal bands suggest reinforcement.
            float p=u/5.5f,q=v/5.5f;
            float warp=std::cos(tau*p), weft=std::cos(tau*q);
            float cross=std::cos(tau*.5f*p)*std::cos(tau*.5f*q);
            float lock=sat(.5f+2*cross);
            float rib=lock*warp+(1-lock)*weft;
            float tape=std::sin(tau*u/42.f);
            float a=rib*5+tape*1.6f+mist*7+speck*3;
            base[i]=rgb(19+a,25+a,34+a);
            ms[i]=mask(0,88+rib*23+mist*18+speck*11);
            depth[i]=rib*.135f+grain*.04f+tape*.08f;
        } else if(m==3) {
            float brush=noise(u/32.f,v/1.3f,seed);
            float a=brush*25+grain*6+mist*12+cut*78;
            base[i]=rgb(82+a,99+a,115+a);
            ms[i]=mask(219,169+brush*33+mist*47-cut*68);
            depth[i]=brush*.052f+grain*.029f-cut*.38f;
        } else {
            // Recessed luminous microcells under a continuous polished lens.
            float l=std::cos(tau*u/8.f)+std::cos(tau*v/8.f);
            float cells=sat(.42f-l);
            base[i]=rgb(30+cells*26,192+cells*43,236+cells*19);
            em[i]=rgb(1,159+cells*49,221+cells*34);
            ms[i]=mask(8,201);
            depth[i]=0;
        }
    }
    for(int y=1;y<height-1;++y) for(int x=1;x<width-1;++x) {
        if(tile(x,y)>=5) continue;
        int i=x+y*width;
        float a=(depth[i-1]-depth[i+1])*.5f;
        float b=(depth[i+width]-depth[i-width])*.5f;
        // Source tangent space is Y-up. HeroImport performs Unreal's green inversion.
        float scale=127.5f/std::sqrt(a*a+b*b+1);
        normal[i]=rgb(127.5f+a*scale,127.5f+b*scale,127.5f+scale);
    }
    transfer(true);
}

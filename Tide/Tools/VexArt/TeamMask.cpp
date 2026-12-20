// Team colour coverage for Crew11 tile UVs. Keep face, ears, neck and hair neutral.
#include <cstdio>
int main() {
    for(int y=0;y<2048;++y) for(int x=0;x<2048;++x){
        const int tile=(y/512)*2+x/1024;
        // strongest on ceramic, a light mix on the deep metal and the light strips
        putchar(tile==1 ? 231 : tile==0 ? 0 : tile==4 ? 235 : 0);
    }
}

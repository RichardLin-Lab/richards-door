// Offline HWND fixture. No platform tools, transport or device code.
#include "../app/src/portal_window.h"
#include <stdio.h>
static int
exercise_grip(HWND owner, bool stone, int band, const char *label) {
    HWND g = yz_grip.hwnd;
    int b = yz_grip.band, a = b / 3;
    if (!g || !IsWindowVisible(g) || b < 8 || yz_grip.head < 0) return 20;
    if (stone != (yz_grip.head>0)) return 21;
    if (b!=(band*yz_grip.dpi+95)/96) return 22;
    HRGN r = CreateRectRgn(0,0,0,0);
    int w=yz_grip.w, h=yz_grip.h;
    if (GetWindowRgn(g,r)!=COMPLEXREGION || PtInRegion(r,w/2,h/2) ||
        PtInRegion(r,b,b) || PtInRegion(r,w/2,b+1) || PtInRegion(r,w-b-1,h-b-1) ||
        !PtInRegion(r,w/2,b-1) || !PtInRegion(r,w-1,h/2) ||
        !PtInRegion(r,b/2,h/2) || !PtInRegion(r,w/2,h-b)) return 23;
    DeleteObject(r);
    // A right click on the trim opens the source drawer. The hollow centre must not.
    SendMessageW(g,WM_RBUTTONUP,0,MAKELPARAM(b-a,h/2));
    SendMessageW(g,WM_RBUTTONUP,0,MAKELPARAM(w/2,h/2));
    RECT initial;
    GetWindowRect(owner,&initial);
    const int W = initial.right-initial.left, H = initial.bottom-initial.top;
    const int actions[][5] = {
        {b-a, h/2, HTCAPTION, 37, -50}, {w-b+a,h/2,HTCAPTION, -37, 50},
        {w/2, b-a, HTCAPTION, -20, -100}, {w/2,h-b+a,HTCAPTION, 20, 100},
        {2,h/2,HTLEFT,-36,0}, {w-3,h/2,HTRIGHT,36,0},
        {w/2,2,HTTOP,0,-46}, {w/2,h-3,HTBOTTOM,0,46},
        {b/2,b/2,HTTOPLEFT,-32,-60}, {w-b/2,b/2,HTTOPRIGHT,32,-60},
        {b/2,h-b/2,HTBOTTOMLEFT,-32,60}, {w-b/2,h-b/2,HTBOTTOMRIGHT,32,60}
    };
    int checks=0;
    for (int i=0;i<12;i++) {
        for (int sign=-1;sign<=1;sign+=2) {
            const int *t=actions[i];
            POINT start={t[0],t[1]};
            int hit=t[2];
            if (!ClientToScreen(g,&start) || yz_grip_hit(t[0],t[1])!=hit) return 24;
            SendMessageW(g,WM_LBUTTONDOWN,MK_LBUTTON,MAKELPARAM(t[0],t[1]));
            if (GetCapture()!=g || yz_grip.hit!=hit) return 25;
            int dx=t[3]*sign,dy=t[4]*sign;
            for (int step=0;step<=4;step++) {
                POINT p={start.x+dx*step/4,start.y+dy*step/4};
                ScreenToClient(g,&p);
                SendMessageW(g,WM_MOUSEMOVE,MK_LBUTTON,MAKELPARAM(p.x,p.y));
                RECT changed;
                GetWindowRect(owner,&changed);
                if (!step && !EqualRect(&initial,&changed)) return 26;
            }
            RECT before,after;
            GetWindowRect(owner,&before);
            POINT end={start.x+dx,start.y+dy};
            ScreenToClient(g,&end);
            SendMessageW(g,WM_LBUTTONUP,0,MAKELPARAM(end.x,end.y));
            GetWindowRect(owner,&after);
            if (GetCapture()==g || yz_grip.hit || !EqualRect(&before,&after)) return 27;
            int width=after.right-after.left,height=after.bottom-after.top;
            if (hit==HTCAPTION) {
                if (width!=W || height!=H || after.left!=initial.left+dx ||
                        after.top!=initial.top+dy) return 28;
            } else {
                if ((width-W)*sign<=0 || (height-H)*sign<=0 ||
                    abs(width*H-W*height)>max(W,H)) return 29;
                if (t[0]<w/2 && after.right!=initial.right) return 30;
                if (t[0]>w/2 && after.left!=initial.left) return 31;
                if (t[1]<h/2 && after.bottom!=initial.bottom) return 32;
                if (t[1]>h/2 && after.top!=initial.top) return 33;
            }
            SetWindowPos(owner,NULL,initial.left,initial.top,W,H,SWP_NOACTIVATE|SWP_NOZORDER);
            checks++;
        }
    }
    SendMessageW(g,WM_LBUTTONDOWN,MK_LBUTTON,MAKELPARAM(b/2,h/2));
    SendMessageW(g,WM_CANCELMODE,0,0);
    if (GetCapture()==g || yz_grip.hit) return 34;
    printf("PASS %s, %d grips, movement, proportional resizing, opposite anchors, cancellation, hollow client and title area\n",
           label,checks);
    return 0;
}

int main(int argc, char **argv) {
    bool twin = argc>1 && argv[1][0]=='t';
    bool warp = argc>1 && argv[1][0]=='w';
    bool smoke = argc>1 && argv[1][0]=='s' && argv[1][1]=='m';
    bool blink = argc>1 && argv[1][0]=='b';
    bool stone = argc>1 && !twin && !warp && !smoke && !blink;
    bool partial = false;
    SDL_SetHint(SDL_HINT_WINDOW_ACTIVATE_WHEN_SHOWN, "0");
    if(!SDL_Init(SDL_INIT_VIDEO))return 2;
    SDL_Window *win=SDL_CreateWindow("Portal offline",330,610,SDL_WINDOW_HIDDEN|SDL_WINDOW_BORDERLESS|SDL_WINDOW_RESIZABLE);
    if(!win)return 3;
    SDL_SetWindowPosition(win,-15000,-14000);
    HWND h=SDL_GetPointerProperty(SDL_GetWindowProperties(win),SDL_PROP_WINDOW_WIN32_HWND_POINTER,NULL);
    if(!SDL_SetWindowAspectRatio(win,330.0f/610,330.0f/610))return 13;
    if(!yz_portal_prepare(win))return 4;
    if(!SDL_ShowWindow(win))return 5;
    SDL_Renderer *renderer=NULL;
    SDL_Texture *video=NULL;
    int samples=0;
    if(warp){
        renderer=SDL_CreateRenderer(win,NULL);
        if(!renderer)return 60;
        video=SDL_CreateTexture(renderer,SDL_PIXELFORMAT_IYUV,320,600,SDL_TEXTUREACCESS_STREAMING);
        if(!video)return 61;
        static Uint8 picture[320*600*3/2];
        memset(picture,128,sizeof(picture));
        for(int j=0;j<600;j++)for(int i=0;i<320;i++)picture[j*320+i]=((j/30+i/40)%2)?210:34;
        if(!SDL_UpdateTexture(video,NULL,picture,320))return 62;
    }
    HRGN check=CreateRectRgn(0,0,1,1);
    if(GetWindowRgn(h,check)!=NULLREGION)return 6;
    if(GetWindowLongW(h,GWL_STYLE)&WS_CAPTION)return 7;
    uint64_t start=SDL_GetTicks();
    int count=0, bad=0, nativeMoves=0;
    Uint64 waits[120] = {0};
    while(SDL_GetTicks()-start<16000) {
        SDL_Event ev;
        while(SDL_PollEvent(&ev)){
            if(ev.type==SDL_EVENT_QUIT)return 8;
            if(warp&&ev.type==SDL_EVENT_WINDOW_EXPOSED&&yz_warp.fraction){
                SDL_RenderClear(renderer);
                if(!yz_warp_draw(renderer,video,NULL,0,false)){printf("geometry error %s\n",SDL_GetError());return 63;}
                SDL_RenderPresent(renderer);yz_warp_present();samples++;
            }
        }
        HWND rim=(HWND)GetPropW(h,YZ_RIM);
        if(!GetPropW(h,YZ_WAIT)) {
            if(!rim||SDL_GetTicks()-start<(stone?440:blink?1150:warp?2850:740)||(!count&&SDL_GetTicks()-start>=4900))return 9;
            if(GetWindowRgn(h,check)==NULLREGION)return 10;
            if(!count)printf("visible after %llu ms\n",(unsigned long long)(SDL_GetTicks()-start));
            if (!count) {
                if(warp||smoke||blink){
                    if(warp&&(!partial||samples<6))return 64;
                    printf("PASS opening %s, %d IYUV mesh redraws\n",argv[1],samples);
                    if(!yz_grip.hwnd||!IsWindowVisible(yz_grip.hwnd))return 65;
                    int gripResult=exercise_grip(h,false,smoke?18:16,argv[1]);
                    if(gripResult)return gripResult;
                    uint64_t closing=SDL_GetTicks();
                    SendMessageW(h,WM_CLOSE,0,0);if(!yz_folding)return 66;
                    bool done=false,covered=false;
                    while(!done&&SDL_GetTicks()-closing<1300){
                        SDL_Event e;while(SDL_PollEvent(&e)){
                            if(e.type==SDL_EVENT_WINDOW_CLOSE_REQUESTED||e.type==SDL_EVENT_QUIT)done=true;
                            if(warp&&e.type==SDL_EVENT_WINDOW_EXPOSED&&yz_warp.fraction){
                                SDL_RenderClear(renderer);
                                if(!yz_warp_draw(renderer,video,NULL,0,false))return 67;
                                SDL_RenderPresent(renderer);yz_warp_present();
                            }
                        }
                        if(GetWindowRgn(h,check)==NULLREGION)covered=true;
                        SDL_Delay(4);
                    }
                    if(!done||!covered)return 68;
                    uint64_t span=SDL_GetTicks()-closing;
                    if(span<(warp?855:725)||(warp&&yz_warp.fraction!=0))return 69;
                    printf("PASS frameless close %s, %llu ms\n",argv[1],(unsigned long long)span);
                    if(video)SDL_DestroyTexture(video);
                    if(renderer)SDL_DestroyRenderer(renderer);
                    DeleteObject(check);SDL_DestroyWindow(win);SDL_Quit();return 0;
                }
                if (twin && !partial) return 36;
                int result=exercise_grip(h,stone,stone?48:twin?18:16,stone?"obsidian with header":twin?"twin without header":"fire without header");
                if(result)return result;
            }
            int height=count<90?610:420+(count*37)%230;
            Uint64 before = SDL_GetTicksNS();
            SetWindowPos(h,NULL,-15000+(count*23)%200,-14000-((count*93)%720),330,height,SWP_NOZORDER|SWP_NOACTIVATE);
            waits[count]=SDL_GetTicksNS()-before;
            POINT pt={0};RECT cast,frame;
            ClientToScreen(h,&pt);GetClientRect(h,&cast);
            HWND displayed=(HWND)GetPropW(h,YZ_FAST);
            if(displayed){
                if(!IsWindowVisible(displayed)||GetWindow(displayed,GW_OWNER)!=h)return 46;
                nativeMoves++;
            }else displayed=rim;
            if(!GetWindowRect(displayed,&frame))return 47;
            int gap=pt.x-frame.left;
            if(gap<1||pt.y-frame.top!=gap+yz_grip.head||frame.right-pt.x-cast.right!=gap||frame.bottom-pt.y-cast.bottom!=gap){printf("at %d gap %d top %ld bottom %ld\n",count,gap,pt.y-frame.top,frame.bottom-pt.y-cast.bottom);bad++;}
            RECT grip;
            int pad = yz_grip.band;
            if(!GetWindowRect(yz_grip.hwnd,&grip) || grip.left!=pt.x-pad ||
               grip.right!=pt.x+cast.right+pad || grip.top!=pt.y-yz_grip.head-pad ||
               grip.bottom!=pt.y+cast.bottom+pad) return 35;
            if(++count==120)break;
        }else if(GetWindowRgn(h,check)!=NULLREGION){
            if(warp){
                if(SDL_GetTicks()-start<1190)return 68;
                RECT extent;
                if(GetRgnBox(check,&extent)==COMPLEXREGION && extent.right-extent.left>34 &&
                     extent.bottom-extent.top<592 && !PtInRegion(check,1,1)) partial=true;
                SDL_Delay(3);continue;
            }
            if(!twin || SDL_GetTicks()-start<900)return 11;
            RECT slice;
            if(GetRgnBox(check,&slice)==SIMPLEREGION && slice.bottom>0 && slice.bottom<610)partial=true;
        }
        SDL_Delay(7);
    }
    for(int pass=0;pass<2;pass++){
        int start=pass?90:0,n=pass?30:90,slow=0;
        Uint64 *v=waits+start;
        for(int i=0;i<n;i++){
            if(v[i]>16666667)slow++;
            for(int j=i;j>0&&v[j]<v[j-1];j--){
                Uint64 t=v[j];v[j]=v[j-1];v[j-1]=t;
            }
        }
        printf("SetWindowPos %s (ms): median %.3f p95 %.3f max %.3f slow %d/%d\n",
               pass?"resize":"move",v[n/2]*1e-6,v[(n*95-1)/100]*1e-6,v[n-1]*1e-6,slow,n);
    }
    printf("120 vertical moves including 30 resizes, %d mismatches\n",bad);
    if(nativeMoves!=120){printf("native handoffs %d\n",nativeMoves);return 48;}
    Uint64 settle=SDL_GetTicks();
    while(yz_cache.running&&SDL_GetTicks()-settle<1300){
        SDL_Event ev;while(SDL_PollEvent(&ev)){}
        SDL_Delay(4);
    }
    HWND live=(HWND)GetPropW(h,YZ_RIM);
    RECT restored,rclient;POINT org={0};
    ClientToScreen(h,&org);GetClientRect(h,&rclient);
    if(yz_cache.running||!IsWindowVisible(live)||!GetWindowRect(live,&restored))return 49;
    int outset=org.x-restored.left;
    if(outset<=0||org.y-restored.top!=outset+yz_grip.head||
       restored.right-org.x-rclient.right!=outset||restored.bottom-org.y-rclient.bottom!=outset)return 50;
    printf("PASS cached moves 120/120 and aligned animated frame restored\n");
    if (twin) {
        HWND rim=(HWND)GetPropW(h,YZ_RIM);
        SendMessageW(h,YZ_REPLAY,0,(LPARAM)rim);
        if(!GetPropW(h,YZ_WAIT)||GetWindowRgn(h,check)!=NULLREGION)return 39;
        SendMessageW(h,YZ_SLIDE,4800,(LPARAM)rim);
        if(GetWindowRgn(h,check)!=SIMPLEREGION)return 40;
        SendMessageW(h,YZ_REVEAL,0,0);
        if(GetPropW(h,YZ_WAIT)||GetWindowRgn(h,check)==NULLREGION)return 41;
        uint64_t closing=SDL_GetTicks();
        SendMessageW(h, WM_CLOSE, 0, 0);
        if (!yz_folding) return 37;
        bool covered=false, done=false;
        while (!done && SDL_GetTicks()-closing<1400) {
            SDL_Event event;
            while (SDL_PollEvent(&event)) {
                if (event.type==SDL_EVENT_WINDOW_CLOSE_REQUESTED || event.type==SDL_EVENT_QUIT) done=true;
            }
            if (GetWindowRgn(h,check)==NULLREGION) covered=true;
            SDL_Delay(6);
        }
        if (!done || !covered || SDL_GetTicks()-closing<640) return 38;
        printf("PASS progressive reveal, reverse fold, native close in %llu ms\n",
               (unsigned long long)(SDL_GetTicks()-closing));
    }
    DeleteObject(check);
    SDL_DestroyWindow(win);SDL_Quit();
    return count==120&&!bad?0:12;
}

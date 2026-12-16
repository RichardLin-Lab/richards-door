#ifndef YZ_MOTION_ATLAS_H
#define YZ_MOTION_ATLAS_H
#include <stdint.h>
#include <wchar.h>
// The desktop renderer publishes one premultiplied, transparent 1.5x trim.
// The middle is never copied from the client. No device pixels cross this link.
#define YZ_FAST L"Relay.Fast.v1"
#define YZ_ATLAS L"Relay.Atlas.v1"
#define YZ_IDLE 0x55c5
#define YZ_BACK (WM_APP + 0x4aa)
#define YZ_BAR L"Relay.Bar.v1"
#define YZ_AW 636
#define YZ_AH 1068
#define YZ_AP 117
static struct {
    HWND hwnd, rim;
    const uint32_t *atlas;
    HDC dc;
    HBITMAP bitmap,old;
    uint32_t *pixels;
    int cap_w,cap_h,w,h,header;
    uintptr_t generation;
    DWORD updated;
    bool running;
} yz_cache;

static void
yz_motion_end(HWND h) {
    KillTimer(h,YZ_IDLE);
    RemovePropW(h,YZ_FAST);
    if (yz_cache.hwnd && yz_cache.running) ShowWindow(yz_cache.hwnd,SW_HIDE);
    yz_cache.running=false;
}

static void
yz_motion_free(HWND h) {
    yz_motion_end(h);
    if(yz_cache.hwnd)DestroyWindow(yz_cache.hwnd);
    if(yz_cache.atlas)UnmapViewOfFile(yz_cache.atlas);
    if(yz_cache.bitmap){
        SelectObject(yz_cache.dc,yz_cache.old);
        DeleteObject(yz_cache.bitmap);
    }
    if(yz_cache.dc)DeleteDC(yz_cache.dc);
    memset(&yz_cache,0,sizeof(yz_cache));
}

static bool
yz_motion_ready(HWND h,HWND rim,int w,int height) {
    if(yz_cache.rim && yz_cache.rim!=rim)yz_motion_free(h);
    if(!yz_cache.atlas){
        DWORD pid=0;
        GetWindowThreadProcessId(rim,&pid);
        wchar_t name[120];
        swprintf(name,120,L"Local\\Richard.Motion.1.%lu.%llu",(unsigned long)pid,
                 (unsigned long long)(uintptr_t)rim);
        HANDLE map=OpenFileMappingW(FILE_MAP_READ,FALSE,name);
        if(!map)return false;
        yz_cache.atlas=MapViewOfFile(map,FILE_MAP_READ,0,0,YZ_AW*YZ_AH*4);
        CloseHandle(map);
        if(!yz_cache.atlas)return false;
        yz_cache.rim=rim;
    }
    if(!yz_cache.hwnd){
        yz_cache.hwnd=CreateWindowExW(WS_EX_NOACTIVATE|WS_EX_LAYERED|WS_EX_TRANSPARENT|WS_EX_TOOLWINDOW,
                       L"STATIC",L"",WS_POPUP,0,0,1,1,h,NULL,GetModuleHandleW(NULL),NULL);
        if(!yz_cache.hwnd)return false;
    }
    if(!yz_cache.dc)yz_cache.dc=CreateCompatibleDC(NULL);
    if(!yz_cache.dc)return false;
    if(w>yz_cache.cap_w||height>yz_cache.cap_h){
        int cw=(w+127)&~127,ch=(height+255)&~255;
        BITMAPINFO bmi={0};
        bmi.bmiHeader.biSize=sizeof(BITMAPINFOHEADER);
        bmi.bmiHeader.biWidth=cw;bmi.bmiHeader.biHeight=-ch;
        bmi.bmiHeader.biPlanes=1;bmi.bmiHeader.biBitCount=32;
        void *pixels=NULL;
        HBITMAP bmp=CreateDIBSection(yz_cache.dc,&bmi,DIB_RGB_COLORS,&pixels,NULL,0);
        if(!bmp)return false;
        HBITMAP prev=SelectObject(yz_cache.dc,bmp);
        if(!prev){DeleteObject(bmp);return false;}
        if(yz_cache.bitmap)DeleteObject(prev);else yz_cache.old=prev;
        yz_cache.bitmap=bmp;yz_cache.pixels=pixels;
        yz_cache.cap_w=cw;yz_cache.cap_h=ch;yz_cache.w=0;
    }
    return true;
}

static int
yz_axis(int v,int n,int pad,int extent){
    if(v<pad)return v*YZ_AP/pad;
    if(v>=n-pad)return extent-YZ_AP+(v-n+pad)*YZ_AP/pad;
    return YZ_AP+(v-pad)*(extent-2*YZ_AP)/(n-2*pad);
}

static bool
yz_motion_place(HWND h, HWND rim) {
    if(yz_folding || GetPropW(h,YZ_WAIT)|| !IsWindowVisible(h)||!IsWindowVisible(rim)
            ||IsZoomed(h)||IsIconic(h))return false;
    uintptr_t serial=(uintptr_t)GetPropW(rim,YZ_ATLAS);
    DWORD metric=(DWORD)(uintptr_t)GetPropW(rim,YZ_GRIP_METRICS);
    int dpi=HIWORD(metric),head=HIBYTE(LOWORD(metric));
    if(!serial || dpi<48 || dpi>768)return false;
    POINT origin={0}; RECT client;
    if(!GetClientRect(h,&client)||!ClientToScreen(h,&origin)||client.right<2||client.bottom<2)return false;
    int pad=(78*dpi+95)/96;
    int w=client.right+2*pad,height=client.bottom+head+2*pad;
    if(w>8192||height>8192||(uint64_t)w*height>18000000||!yz_motion_ready(h,rim,w,height))return false;
    POINT pos={origin.x-pad,origin.y-head-pad};
    HWND shell=yz_cache.hwnd;
    if(yz_cache.w!=w||yz_cache.h!=height||yz_cache.generation!=serial||head!=yz_cache.header){
        int xs[8192];
        for(int x=0;x<w;x++)xs[x]=yz_axis(x,w,pad,YZ_AW);
        for(int y=0;y<height;y++){
            int k=yz_axis(y,height,pad,YZ_AH);
            if(head&&y>=pad&&y<pad+head)k=YZ_AP+(y-pad)*46/head;
            const uint32_t *src=yz_cache.atlas+k*YZ_AW;
            uint32_t *dest=yz_cache.pixels+y*yz_cache.cap_w;
            if(y<pad+head||y>=height-pad){
                for(int x=0;x<w;x++)dest[x]=src[xs[x]];
            }else{
                for(int x=0;x<pad;x++){dest[x]=src[xs[x]];dest[w-1-x]=src[xs[w-1-x]];}
                memset(dest+pad,0,(w-2*pad)*4);
            }
        }
        BLENDFUNCTION blend={AC_SRC_OVER,0,255,AC_SRC_ALPHA};
        SIZE sz={w,height};POINT zero={0};
        if(!UpdateLayeredWindow(shell,NULL,&pos,&sz,yz_cache.dc,&zero,0,&blend,ULW_ALPHA))return false;
        yz_cache.generation=serial;yz_cache.w=w;yz_cache.h=height;yz_cache.header=head;
    }else if(!SetWindowPos(shell,NULL,pos.x,pos.y,0,0,SWP_NOSIZE|SWP_NOACTIVATE|SWP_NOZORDER|SWP_NOOWNERZORDER))return false;
    if(!yz_cache.running||!GetPropW(h,YZ_FAST)){
        if(!SetPropW(h,YZ_FAST,(HANDLE)shell))return false;
        ShowWindow(shell,SW_SHOWNOACTIVATE);
        yz_cache.running=true;
        UINT flags=SWP_NOSIZE|SWP_NOACTIVATE|SWP_NOZORDER|SWP_NOOWNERZORDER|SWP_ASYNCWINDOWPOS;
        SetWindowPos(rim,NULL,-30000,-30000,0,0,flags);
        HWND bar=(HWND)GetPropW(rim,YZ_BAR);
        if(bar&&GetWindow(bar,GW_OWNER)==h)SetWindowPos(bar,NULL,-30000,-30000,0,0,flags);
    }
    yz_cache.updated=GetTickCount();
    if(!SetTimer(h,YZ_IDLE,88,NULL))return false;
    return true;
}
#endif

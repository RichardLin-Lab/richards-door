#ifndef RICHARD_WARP_H
#define RICHARD_WARP_H
#include "portal_swirl.h"
#define YZ_WARP (WM_APP+0x4ab)
static struct {
    HWND owner;
    SDL_WindowID id;
    int fraction, applied, width, height;
    bool queued, drawing, indexed;
    rd_point mesh[RD_VERTICES];
    SDL_Vertex vertex[RD_VERTICES];
    int indices[RD_INDICES];
} yz_warp;

static void yz_warp_schedule(int n){
    // A stationary Android screen may not produce any new frames.
    if(yz_warp.fraction==n && !n)return;
    yz_warp.fraction=n;
    if (!yz_warp.id || yz_warp.queued) return;
    SDL_Event ev={0};
    ev.type=SDL_EVENT_WINDOW_EXPOSED;
    ev.window.windowID=yz_warp.id;
    yz_warp.queued=SDL_PushEvent(&ev);
}
static bool yz_warp_draw(SDL_Renderer *renderer,SDL_Texture *texture,
                         const SDL_FRect *src,int rotation,bool mirror){
    if(!yz_warp.fraction)return false;
    int w,h;
    if(!SDL_GetCurrentRenderOutputSize(renderer,&w,&h)||w<1||h<1)return false;
    if(!yz_warp.indexed){rd_links(yz_warp.indices);yz_warp.indexed=true;}
    rd_shape(yz_warp.mesh,w,h,yz_warp.fraction*.0001f);
    float sx=src?src->w/texture->w:1,sy=src?src->h/texture->h:1;
    for(int i=0;i<RD_VERTICES;i++){
        rd_point p=yz_warp.mesh[i];
        float u=p.u,v=p.v;
        if(rotation==1){u=p.v;v=1-p.u;}
        if(rotation==2){u=1-p.u;v=1-p.v;}
        if(rotation==3){u=1-p.v;v=p.u;}
        if(mirror)u=1-u;
        yz_warp.vertex[i]=(SDL_Vertex){{p.x,p.y},{1,1,1,1},{u*sx,v*sy}};
    }
    yz_warp.drawing=SDL_RenderGeometry(renderer,texture,yz_warp.vertex,RD_VERTICES,
                                       yz_warp.indices,RD_INDICES);
    return yz_warp.drawing;
}
static void yz_warp_present(void){
    yz_warp.queued=false;
    if(!yz_warp.drawing)return;
    yz_warp.drawing=false;
    HWND h=yz_warp.owner;
    RECT b;
    if(!h||!yz_warp.fraction||!GetClientRect(h,&b))return;
    if(yz_warp.applied==yz_warp.fraction&&yz_warp.width==b.right&&yz_warp.height==b.bottom)return;
    // Never expose a rectangular backing surface. Clip to the very same
    // perimeter that was just submitted to the graphics backend.
    POINT pts[RD_RAYS];
    for(int i=0;i<RD_RAYS;i++){
        rd_point p=yz_warp.mesh[RD_RINGS*RD_RAYS+i];
        pts[i]=(POINT){(LONG)lroundf(p.x),(LONG)lroundf(p.y)};
    }
    HRGN mask=CreatePolygonRgn(pts,RD_RAYS,WINDING);
    if(!mask)return;
    yz_warp.applied=yz_warp.fraction;
    yz_warp.width=b.right;yz_warp.height=b.bottom;
    if(!SetWindowRgn(h,mask,FALSE))DeleteObject(mask);
}
#endif

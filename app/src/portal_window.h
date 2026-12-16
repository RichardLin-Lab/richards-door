#ifndef YZ_PORTAL_WINDOW_H
#define YZ_PORTAL_WINDOW_H
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <windows.h>
#include <windowsx.h>
#include <SDL3/SDL.h>

// The cast owns one SDL window. The border is an owned, non-activating visual.
// No video frames, pixels or input are passed to the visual process.
#define YZ_RIM L"Relay.Rim.v2"
#define YZ_WAIT L"Relay.Opening.v2"
#define YZ_SYNC (WM_APP + 0x4a1)
#define YZ_REVEAL (WM_APP + 0x4a2)
#define YZ_TIMER 0x55c2
#define YZ_SLIDE (WM_APP + 0x4a4)
#define YZ_FOLD (WM_APP + 0x4a5)
#define YZ_COVER (WM_APP + 0x4a6)
#define YZ_REPLAY (WM_APP + 0x4a7)
#define YZ_EXIT_TIMER 0x55c4
static bool yz_folding;
static WNDPROC yz_window_proc;
static bool yz_positioning;

// One SDL mirror per process. The painter stays click-through. Only the
// non-activating annulus around its solid trim receives desktop mouse input.
#define YZ_GRIP_METRICS L"Relay.Grip.v1"
#define YZ_GRIP_SYNC (WM_APP + 0x4a3)
#define YZ_GRIP_CLASS L"TomDoor.FrameGrip.1"
#define YZ_GRIP_TIMER 0x55c3
#include "portal_motion.h"
#include "portal_warp.h"
static struct {
    HWND hwnd;
    int w, h, band, head, dpi;
    int hit;
    RECT initial;
    POINT press;
} yz_grip;

static int
yz_grip_hit(int x, int y) {
    int b = yz_grip.band, w = yz_grip.w, h = yz_grip.h;
    if (x < 0 || y < 0 || x >= w || y >= h ||
        (x >= b && x < w-b && y >= b && y < h-b)) return HTNOWHERE;
    int edge = min(b / 2, MulDiv(9, yz_grip.dpi, 96));
    int corner = b + MulDiv(12, yz_grip.dpi, 96);
    if (x < corner && y < corner) return HTTOPLEFT;
    if (x >= w-corner && y < corner) return HTTOPRIGHT;
    if (x < corner && y >= h-corner) return HTBOTTOMLEFT;
    if (x >= w-corner && y >= h-corner) return HTBOTTOMRIGHT;
    if (x < edge) return HTLEFT;
    if (x >= w-edge) return HTRIGHT;
    if (y < edge) return HTTOP;
    if (y >= h-edge) return HTBOTTOM;
    return HTCAPTION;
}

static void
yz_grip_cursor(int hit) {
    int id = hit == HTTOPLEFT || hit == HTBOTTOMRIGHT ? 32642 :
             hit == HTTOPRIGHT || hit == HTBOTTOMLEFT ? 32643 :
             hit == HTLEFT || hit == HTRIGHT ? 32644 :
             hit == HTTOP || hit == HTBOTTOM ? 32645 : 32646;
    SetCursor(LoadCursorW(NULL, MAKEINTRESOURCEW(id)));
}

static void
yz_grip_move(HWND owner, POINT pt) {
    RECT r = yz_grip.initial;
    int dx = pt.x - yz_grip.press.x, dy = pt.y - yz_grip.press.y;
    int hit = yz_grip.hit;
    if (hit == HTCAPTION) {
        SetWindowPos(owner, NULL, r.left+dx, r.top+dy, 0, 0,
                     SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        return;
    }
    // Project the pointer displacement onto the original diagonal. Opposite
    // corners stay fixed. Edge drags keep the opposite edge midpoint fixed.
    int sx = hit == HTLEFT || hit == HTTOPLEFT || hit == HTBOTTOMLEFT ? -1 :
             hit == HTRIGHT || hit == HTTOPRIGHT || hit == HTBOTTOMRIGHT ? 1 : 0;
    int sy = hit == HTTOP || hit == HTTOPLEFT || hit == HTTOPRIGHT ? -1 :
             hit == HTBOTTOM || hit == HTBOTTOMLEFT || hit == HTBOTTOMRIGHT ? 1 : 0;
    double w = r.right-r.left, h = r.bottom-r.top;
    double vx = sx*w, vy = sy*h;
    double k = 1.0+(dx*vx+dy*vy)/(vx*vx+vy*vy);
    int base = yz_grip.head ? 128 : 110;
    double low = min(1.0, MulDiv(base, yz_grip.dpi, 96)/min(w,h));
    // Include the renderer's outer particle padding in its texture budget.
    double pad = MulDiv(156, yz_grip.dpi, 96);
    double high = max(1.0, (8192.0-pad)/max(w,h));
    if ((w*high+pad)*(h*high+pad)>20000000.0) {
        double sum = pad*(w+h);
        high = max(1.0,(sqrt(sum*sum+4*w*h*(20000000.0-pad*pad))-sum)/(2*w*h));
    }
    k = max(low, min(high,k));
    int nw = (int)(w*k+.5), nh = (int)(h*k+.5);
    int x = sx < 0 ? r.right-nw : sx ? r.left : r.left+((int)w-nw)/2;
    int y = sy < 0 ? r.bottom-nh : sy ? r.top : r.top+((int)h-nh)/2;
    SetWindowPos(owner, NULL, x, y, nw, nh, SWP_NOZORDER | SWP_NOACTIVATE);
}

static void
yz_grip_cancel(HWND g) {
    yz_grip.hit = 0;
    if (GetCapture() == g) ReleaseCapture();
}

static LRESULT CALLBACK
yz_grip_proc(HWND g, UINT msg, WPARAM w, LPARAM l) {
    HWND owner = GetWindow(g, GW_OWNER);
    switch (msg) {
        case WM_MOUSEACTIVATE: return MA_NOACTIVATE;
        case WM_SETCURSOR: {
            POINT p;
            if (GetCursorPos(&p) && ScreenToClient(g,&p))
                yz_grip_cursor(yz_grip.hit ? yz_grip.hit : yz_grip_hit(p.x,p.y));
            return TRUE;
        }
        case WM_RBUTTONUP: {
            // Only the hollow Win32 grip receives this gesture. The Android
            // client keeps its own right-click / back action inside the frame.
            const char *tag = getenv("YZ_DROP_TAG");
            if (tag && *tag && !yz_grip.hit && !yz_folding && owner
                    && !GetPropW(owner, YZ_WAIT)
                    && yz_grip_hit(GET_X_LPARAM(l),GET_Y_LPARAM(l))) {
                printf("\n%s@pocket\n", tag);
                fflush(stdout);
            }
            return 0;
        }
        case WM_LBUTTONDOWN: {
            POINT p = { GET_X_LPARAM(l), GET_Y_LPARAM(l) };
            int hit = yz_grip_hit(p.x,p.y);
            if (!hit || !owner || !GetWindowRect(owner,&yz_grip.initial)
                    || !ClientToScreen(g,&p)) return 0;
            if (MonitorFromWindow(owner, MONITOR_DEFAULTTONULL)) SetForegroundWindow(owner);
            yz_grip.press = p;
            yz_grip.hit = hit;
            SetCapture(g);
            if (GetCapture() != g) yz_grip.hit = 0;
            yz_grip_cursor(hit);
            return 0;
        }
        case WM_MOUSEMOVE:
        case WM_LBUTTONUP:
            if (yz_grip.hit && GetCapture() == g) {
                POINT p = { GET_X_LPARAM(l), GET_Y_LPARAM(l) };
                if (owner && ClientToScreen(g,&p)) yz_grip_move(owner,p);
                if (msg == WM_LBUTTONUP || !(w & MK_LBUTTON)) yz_grip_cancel(g);
            }
            return 0;
        case WM_CANCELMODE:
        case WM_CAPTURECHANGED:
            yz_grip_cancel(g);
            return 0;
        case WM_TIMER: {
            HWND rim = (HWND)GetPropW(owner,YZ_RIM);
            if (w == YZ_GRIP_TIMER && (!rim || GetWindow(rim,GW_OWNER) != owner ||
                                      !IsWindowVisible(rim))) {
                yz_grip_cancel(g);
                ShowWindow(g,SW_HIDE);
                KillTimer(g,YZ_GRIP_TIMER);
            }
            return 0;
        }
        case WM_NCDESTROY:
            yz_grip.hwnd = NULL;
            yz_grip.hit = yz_grip.band = 0;
            break;
    }
    return DefWindowProcW(g,msg,w,l);
}

static HWND
yz_grip_create(HWND owner) {
    WNDCLASSW cls = { .lpfnWndProc = yz_grip_proc,
        .hInstance = GetModuleHandleW(NULL), .lpszClassName = YZ_GRIP_CLASS,
        .hbrBackground = (HBRUSH)GetStockObject(BLACK_BRUSH) };
    if (!RegisterClassW(&cls) && GetLastError()!=ERROR_CLASS_ALREADY_EXISTS) return NULL;
    HWND g = CreateWindowExW(WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_LAYERED,
            cls.lpszClassName, L"", WS_POPUP, 0,0,1,1,owner,NULL,cls.hInstance,NULL);
    // An alpha-zero layered window would be transparent to clicks.
    if (g && !SetLayeredWindowAttributes(g,0,1,LWA_ALPHA)) {
        DestroyWindow(g);
        return NULL;
    }
    return g;
}

static void
yz_grip_fit(HWND owner) {
    HWND rim = (HWND)GetPropW(owner,YZ_RIM);
    HWND g = yz_grip.hwnd;
    DWORD data = rim && GetWindow(rim,GW_OWNER) == owner ?
                 (DWORD)(uintptr_t)GetPropW(rim,YZ_GRIP_METRICS) : 0;
    int band = LOBYTE(LOWORD(data)), head = HIBYTE(LOWORD(data)), dpi = HIWORD(data);
    POINT p = {0};
    RECT c;
    if (yz_folding || !band || dpi < 48 || dpi > 768 || GetPropW(owner,YZ_WAIT) ||
            !IsWindowVisible(rim) || !IsWindowVisible(owner) || IsIconic(owner) ||
            IsZoomed(owner) || !GetClientRect(owner,&c) || !ClientToScreen(owner,&p)) {
        if (g) {
            yz_grip_cancel(g);
            ShowWindow(g,SW_HIDE);
            KillTimer(g,YZ_GRIP_TIMER);
        }
        return;
    }
    if (!g) {
        g = yz_grip.hwnd = yz_grip_create(owner);
        if (!g) return;
    }
    int width = c.right+2*band, height = c.bottom+head+2*band;
    if (width != yz_grip.w || height != yz_grip.h || band != yz_grip.band) {
        HRGN outer = CreateRectRgn(0,0,width,height);
        HRGN hole = CreateRectRgn(band,band,width-band,height-band);
        bool ok = outer && hole && CombineRgn(outer,outer,hole,RGN_DIFF) != ERROR
                  && SetWindowRgn(g,outer,FALSE);
        if (hole) DeleteObject(hole);
        if (!ok) {
            if (outer) DeleteObject(outer);
            DestroyWindow(g);
            return;
        }
        yz_grip.w=width; yz_grip.h=height; yz_grip.band=band;
    }
    yz_grip.head=head; yz_grip.dpi=dpi;
    if (!IsWindowVisible(g)) SetTimer(g,YZ_GRIP_TIMER,300,NULL);
    SetWindowPos(g,NULL,p.x-band,p.y-head-band,width,height,
                 SWP_NOACTIVATE | SWP_NOZORDER | SWP_SHOWWINDOW);
}


static void
yz_reveal(HWND h) {
    if (GetPropW(h, YZ_WAIT)) {
        yz_warp_schedule(0);
        yz_warp.applied=0;
        RemovePropW(h, YZ_WAIT);
        KillTimer(h, YZ_TIMER);
        SetWindowRgn(h, NULL, TRUE);
        InvalidateRect(h, NULL, FALSE);
        yz_grip_fit(h);
    }
}

static bool
yz_wait_for_rim(HWND h) {
    HRGN empty = CreateRectRgn(0,0,0,0);
    if (!empty) return false;
    if (!SetPropW(h,YZ_WAIT,(HANDLE)1) || !SetWindowRgn(h,empty,TRUE)) {
        DeleteObject(empty);
        RemovePropW(h,YZ_WAIT);
        return false;
    }
    // Recover if the decoration did not start or disappeared mid-animation.
    if (!SetTimer(h,YZ_TIMER,5000,NULL)) yz_reveal(h);
    return true;
}

static LRESULT CALLBACK
yz_portal_proc(HWND h, UINT msg, WPARAM w, LPARAM l) {
    if (msg==WM_TIMER && w==YZ_IDLE) {
        DWORD age=GetTickCount()-yz_cache.updated;
        HWND layer=(HWND)GetPropW(h,YZ_RIM);
        if(age>=88 && GetPropW(h,YZ_FAST)){
            RemovePropW(h,YZ_FAST);
            if(layer && GetWindow(layer,GW_OWNER)==h)PostMessageW(layer,YZ_SYNC,(WPARAM)h,1);
        }
        if(age>700 || !layer || !IsWindow(layer))yz_motion_end(h);
        return 0;
    }
    if(msg==YZ_BACK){
        if(!GetPropW(h,YZ_FAST) && (HWND)l==yz_cache.rim)yz_motion_end(h);
        return 0;
    }
    if((msg==WM_CLOSE||msg==YZ_REPLAY) && yz_cache.running){
        HWND layer=yz_cache.rim;
        yz_motion_end(h);
        if(layer && GetWindow(layer,GW_OWNER)==h)PostMessageW(layer,YZ_SYNC,(WPARAM)h,1);
    }
    if(msg==YZ_WARP){
        HWND rim=(HWND)GetPropW(h,YZ_RIM);
        if(rim && rim==(HWND)l && GetWindow(rim,GW_OWNER)==h && w<=10000 &&
           (GetPropW(h,YZ_WAIT)||yz_folding)){
            yz_warp_schedule((int)w);
            if(!w){
                yz_warp.applied=0;
                HRGN empty=CreateRectRgn(0,0,0,0);
                if(empty&&!SetWindowRgn(h,empty,FALSE))DeleteObject(empty);
            }
        }
        return 0;
    }
    if (msg == YZ_REPLAY) {
        HWND rim = (HWND)GetPropW(h, YZ_RIM);
        if (!yz_folding && rim && (HWND)l == rim && GetWindow(rim, GW_OWNER) == h &&
                !IsZoomed(h) && !IsIconic(h) && !GetPropW(h, YZ_WAIT)) {
            yz_wait_for_rim(h);
            yz_grip_fit(h);
        }
        return 0;
    }
    // Clip the native client, never copy or read its video. The normal reveal
    // and its existing timeout also clear a partial entrance if the rim exits.
    if (msg == YZ_SLIDE || msg == YZ_COVER) {
        HWND rim = (HWND)GetPropW(h, YZ_RIM);
        if (rim && (HWND)l == rim && GetWindow(rim, GW_OWNER) == h &&
                ((msg == YZ_SLIDE && (GetPropW(h, YZ_WAIT) || yz_folding)) ||
                 (msg == YZ_COVER && yz_folding))) {
            RECT b;
            if (GetClientRect(h, &b) && w <= 10000) {
                int height = msg == YZ_COVER ? 0 : MulDiv(b.bottom, (int)w, 10000);
                HRGN r = CreateRectRgn(0, 0, b.right, height);
                if (r && !SetWindowRgn(h, r, TRUE)) DeleteObject(r);
            }
        }
        return 0;
    }
    if (msg == WM_CLOSE && !yz_folding && !GetPropW(h, YZ_WAIT) &&
            !IsIconic(h) && !IsZoomed(h) && IsWindowVisible(h)) {
        HWND rim = (HWND)GetPropW(h, YZ_RIM);
        DWORD_PTR ms = 0;
        if (rim && GetWindow(rim, GW_OWNER) == h && IsWindowVisible(rim) &&
                SendMessageTimeoutW(rim, YZ_FOLD, (WPARAM)h, 0, SMTO_ABORTIFHUNG,
                                    55, &ms) && ms > 0 && ms <= 900 &&
                SetTimer(h, YZ_EXIT_TIMER, (UINT)ms, NULL)) {
            yz_folding = true;
            yz_grip_fit(h);
            EnableWindow(h, FALSE);
            return 0;
        }
    }
    if (msg == WM_TIMER && w == YZ_EXIT_TIMER && yz_folding) {
        KillTimer(h, YZ_EXIT_TIMER);
        return CallWindowProcW(yz_window_proc, h, WM_CLOSE, 0, 0);
    }
    if (msg == YZ_REVEAL || (msg == WM_TIMER && w == YZ_TIMER)) {
        yz_reveal(h);
        return 0;
    }
    if (msg == YZ_GRIP_SYNC) {
        yz_grip_fit(h);
        return 0;
    }
    if (msg == WM_NCHITTEST) {
        // Avoid forwarding a click through distorted coordinates.
        if (yz_warp.fraction && GetPropW(h,YZ_WAIT)) return HTNOWHERE;
        RECT box;
        GetClientRect(h, &box);
        POINT p = { GET_X_LPARAM(l), GET_Y_LPARAM(l) };
        ScreenToClient(h, &p);
        if (PtInRect(&box, p)) {
            int edge = GetSystemMetrics(SM_CXSIZEFRAME);
            if (edge < 3) edge = 3;
            if (IsZoomed(h)) return (p.y < edge * 4 && p.x > box.right/4 && p.x < box.right*3/4) ? HTCAPTION : HTCLIENT;
            bool left = p.x < edge, right = p.x >= box.right - edge;
            if (p.y < edge) return left ? HTTOPLEFT : right ? HTTOPRIGHT : HTTOP;
            if (p.y >= box.bottom - edge) return left ? HTBOTTOMLEFT : right ? HTBOTTOMRIGHT : HTBOTTOM;
            if (left) return HTLEFT;
            if (right) return HTRIGHT;
            // Keep both notification-drawer corners available to Android.
            if ((p.y < edge*4 && p.x > box.right/4 && p.x < box.right*3/4)
                    || (GetKeyState(VK_MENU) & 0x8000)) return HTCAPTION;
        }
    }
    if (msg == WM_NCLBUTTONDBLCLK && w == HTCAPTION) {
        ShowWindow(h, IsZoomed(h) ? SW_RESTORE : SW_MAXIMIZE);
        return 0;
    }
    if (msg == WM_WINDOWPOSCHANGED && !yz_positioning) {
        WINDOWPOS *pos = (WINDOWPOS *)l;
        HWND rim = (HWND)GetPropW(h, YZ_RIM);
        if (rim && GetWindow(rim, GW_OWNER) == h
                && ((pos->flags & (SWP_NOMOVE|SWP_NOSIZE)) != (SWP_NOMOVE|SWP_NOSIZE)
                    || (pos->flags & (SWP_SHOWWINDOW|SWP_HIDEWINDOW)))) {
            yz_positioning = true;
            // Geometry belongs to the owner. Do not wait for a WPF paint on each
            // mouse move. Older renderers and unavailable atlases retain sync.
            if (!yz_motion_place(h,rim)) {
                if (yz_cache.running) yz_motion_end(h);
                SendMessageTimeoutW(rim, YZ_SYNC, (WPARAM)h, 0,
                                    SMTO_ABORTIFHUNG, 90, NULL);
            }
            yz_grip_fit(h);
            yz_positioning = false;
        }
    }
    if (msg == WM_NCDESTROY) {
        yz_warp.owner=NULL; yz_warp.id=0; yz_warp.fraction=0;
        yz_motion_free(h);
        KillTimer(h, YZ_EXIT_TIMER);
        yz_folding = false;
        RemovePropW(h, YZ_RIM);
        RemovePropW(h, YZ_WAIT);
        KillTimer(h, YZ_TIMER);
    }
    return CallWindowProcW(yz_window_proc,h,msg,w,l);
}

static bool
yz_portal_prepare(SDL_Window *window) {
    HWND h = SDL_GetPointerProperty(SDL_GetWindowProperties(window),
                    SDL_PROP_WINDOW_WIN32_HWND_POINTER, NULL);
    if (!h || !(SDL_GetWindowFlags(window) & SDL_WINDOW_BORDERLESS)) return false;
    yz_window_proc = (WNDPROC)SetWindowLongPtrW(h, GWLP_WNDPROC, (LONG_PTR)yz_portal_proc);
    if (!yz_window_proc) return false;
    yz_warp.owner=h; yz_warp.id=SDL_GetWindowID(window);
    // Remove native caption controls even on backends that emulate
    // borderless by retaining WS_CAPTION and handling WM_NCCALCSIZE.
    LONG_PTR style = GetWindowLongPtrW(h, GWL_STYLE);
    if (style & WS_CAPTION) {
        SetWindowLongPtrW(h, GWL_STYLE, (style & ~WS_CAPTION) | WS_POPUP);
        SetWindowPos(h,NULL,0,0,0,0,SWP_NOMOVE|SWP_NOSIZE|SWP_NOZORDER|SWP_NOACTIVATE|SWP_FRAMECHANGED);
    }
    return yz_wait_for_rim(h);
}
#endif

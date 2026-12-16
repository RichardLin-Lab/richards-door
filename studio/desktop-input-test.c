// Desktop-only integration fixture. No device, transport or real ADB.
#include "../app/src/input_manager.c"

int main(int argc, char **argv) {
    if (argc < 3 || strcmp(argv[1], "-s") || strcmp(argv[2], "fixture001")) return 2;
    if (!SDL_Init(SDL_INIT_VIDEO)) return 3;
    SDL_Window *w = SDL_CreateWindow("YingZhou offline test", 420, 305, 0);
    if (!w) return 4;
    SDL_Renderer *r = SDL_CreateRenderer(w, "software");
    if (!r) return 5;
    SDL_SetRenderScale(r, 1.5f, 1.5f);
    struct sc_screen screen = {.window=w, .frame_size={420,305}};
    struct sc_controller ctl = {0};
    sc_vecdeque_init(&ctl.queue);
    if (!sc_vecdeque_reserve(&ctl.queue, 64) || !sc_mutex_init(&ctl.mutex)
            || !sc_cond_init(&ctl.msg_cond)) return 6;
    struct sc_keyboard_uhid keyboard = {0};
    if (!sc_keyboard_uhid_init(&keyboard,&ctl)) return 7;
    struct sc_input_manager_params params = {.controller=&ctl,.screen=&screen,
        .kp=&keyboard.key_processor,.shortcut_mods=SC_SHORTCUT_MOD_LALT|SC_SHORTCUT_MOD_LSUPER};
    sc_input_manager_init(&screen.im,&params);
    puts("[server] YZ_GUARD LOCKED");
    sc_yz_frame_presented(&screen.im,NULL);
    unsigned down=0, up=0, pairs=0;
    bool sent=false, running=true, selected=false;
    uint64_t end=SDL_GetTicks()+140000;
    while(running && SDL_GetTicks()<end) {
        SDL_Event e;
        if (SDL_WaitEventTimeout(&e,60)) {
            if (e.type == SDL_EVENT_QUIT || e.type == SDL_EVENT_WINDOW_CLOSE_REQUESTED) break;
            if (e.type==SDL_EVENT_KEY_DOWN || e.type==SDL_EVENT_KEY_UP) {
                // Only the two public fixture keys. Never accept other text.
                if (e.key.scancode!=SDL_SCANCODE_A && e.key.scancode!=SDL_SCANCODE_8) continue;
                if(e.type==SDL_EVENT_KEY_DOWN)down++;else up++;
            } else if (e.type!=YZ_COMMAND && e.type!=SDL_EVENT_WINDOW_FOCUS_LOST && e.type!=SDL_EVENT_WINDOW_FOCUS_GAINED &&
                       e.type!=SDL_EVENT_WINDOW_MINIMIZED && e.type!=SDL_EVENT_MOUSE_BUTTON_DOWN) continue;
            sc_input_manager_handle_event(&screen.im,&e);
        }
        while(!sc_vecdeque_is_empty(&ctl.queue)) {
            struct sc_control_msg m=sc_vecdeque_pop(&ctl.queue);
            static uint8_t wire[SC_CONTROL_MSG_MAX_SIZE];
            size_t n=sc_control_msg_serialize(&m,wire);
            if(n && wire[0]==12)puts("[server] YZ_KEYS ATTACHED");
            if(n==2 && wire[0]==23){
                selected=wire[1];sent=false;
                puts(selected?"[server] YZ_KEYS ON":"[server] YZ_KEYS OFF");
            }
            if(selected && n==13 && wire[0]==13 && wire[2]==1 && wire[4]==8){
                if(wire[7]==SDL_SCANCODE_A || wire[7]==SDL_SCANCODE_8)sent=true;
                if(!wire[7] && sent){pairs++;sent=false;}
            }
            sc_control_msg_destroy(&m);
        }
        fflush(stdout);
        SDL_SetRenderDrawColor(r,30,32,60,255);SDL_RenderClear(r);
        SDL_SetRenderDrawColor(r,170,221,250,255);
        SDL_RenderDebugText(r,12,92,"OFFLINE TEST / NO PHONE");
        SDL_RenderDebugText(r,12,108,"Use test key A or 8 only");
        SDL_RenderDebugTextFormat(r,12,126,"Focus: %s   HID: %s",SDL_GetKeyboardFocus()==w?"yes":"no",selected?"on":"off");
        SDL_RenderDebugTextFormat(r,12,142,"SDL down/up: %u / %u",down,up);
        SDL_RenderDebugTextFormat(r,12,158,"HID pairs: %u",pairs);
        SDL_RenderDebugTextFormat(r,12,175,"Recent prompt: %s",SDL_GetTicks()<yz_prompt_until?"yes":"no");
        SDL_RenderPresent(r);
    }
    SDL_DestroyRenderer(r);SDL_DestroyWindow(w);SDL_Quit();
    return 0;
}

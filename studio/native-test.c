// Test the same native SDL file handler without a phone or a live ADB session.
#include "../app/src/input_manager.c"

static int key_events;
static void
count_only(struct sc_key_processor *kp, const struct sc_key_event *e, uint64_t ack) {
    (void) kp; (void) e; (void) ack;
    ++key_events;
}

int main(void) {
    struct sc_controller stub = {0};
    struct sc_input_manager im = {.controller = &stub};
    struct sc_screen fake = {.frame_size = {480, 960}};
    im.screen = &fake;
    sc_vecdeque_init(&stub.queue);
    if (!sc_vecdeque_reserve(&stub.queue, 64) || !sc_mutex_init(&stub.mutex)
            || !sc_cond_init(&stub.msg_cond)) return 8;
    // An interrupted drag must not arrive as a click, even with queued input.
    for (int i = 0; i < 120; ++i) {
        struct sc_control_msg create = {.type = SC_CONTROL_MSG_TYPE_UHID_CREATE};
        struct sc_control_msg up = {.type = SC_CONTROL_MSG_TYPE_INJECT_TOUCH_EVENT,
                                    .inject_touch_event.action = AMOTION_EVENT_ACTION_UP};
        struct sc_control_msg text = {.type = SC_CONTROL_MSG_TYPE_INJECT_TEXT,
                                      .inject_text.text = strdup("fixture")};
        struct sc_control_msg on = {.type = SC_CONTROL_MSG_TYPE_SET_DISPLAY_POWER,
                                    .set_display_power.on = true};
        sc_controller_push_msg(&stub, &create);
        sc_controller_push_msg(&stub, &up);
        sc_controller_push_msg(&stub, &text);
        sc_controller_push_msg(&stub, &on);
        im.mouse_buttons_state = 1;
        im.vfinger_down = true;
        yz_cancel_held_input(&im);
        if (im.mouse_buttons_state || im.vfinger_down || sc_vecdeque_size(&stub.queue) != 3) return 9;
        struct sc_control_msg first = sc_vecdeque_pop(&stub.queue);
        struct sc_control_msg second = sc_vecdeque_pop(&stub.queue);
        struct sc_control_msg last = sc_vecdeque_pop(&stub.queue);
        if (first.type != create.type || second.type != on.type
                || last.type != up.type || last.inject_touch_event.action != AMOTION_EVENT_ACTION_CANCEL) return 10;
    }
    static const struct sc_key_processor_ops ops = {.process_key = count_only};
    struct sc_key_processor keyboard = {.hid = true, .ops = &ops};
    im.kp = &keyboard;
    yz_enabled = yz_locked = yz_blank = true;
    SDL_Event key = {.type = SDL_EVENT_KEY_DOWN};
    key.key.key = SDLK_A;
    key.key.scancode = SDL_SCANCODE_A;
    sc_input_manager_handle_event(&im, &key);
    if (key_events != 0) return 11;
    yz_keyboard = true; // isolated mock, not connected to ADB or a real keyboard
    sc_input_manager_handle_event(&im, &key);
    key.type = SDL_EVENT_KEY_UP;
    sc_input_manager_handle_event(&im, &key);
    if (key_events != 2) return 12;
    key.type = SDL_EVENT_KEY_DOWN;
    key.key.key = SDLK_V;
    key.key.scancode = SDL_SCANCODE_V;
    key.key.mod = SDL_KMOD_LCTRL;
    sc_input_manager_handle_event(&im, &key);
    SDL_Event click = {.type = SDL_EVENT_MOUSE_BUTTON_DOWN};
    sc_input_manager_handle_event(&im, &click);
    if (key_events != 2 || sc_vecdeque_size(&stub.queue) != 0) return 13;
    SDL_Event lost = {.type = SDL_EVENT_WINDOW_FOCUS_LOST};
    sc_input_manager_handle_event(&im, &lost);
    if (yz_keyboard || sc_vecdeque_size(&stub.queue) != 2) return 14;
    struct sc_control_msg stop = sc_vecdeque_pop(&stub.queue);
    if (stop.type != SC_CONTROL_MSG_TYPE_INJECT_TOUCH_EVENT) return 15;
    stop = sc_vecdeque_pop(&stub.queue);
    uint8_t buf[2];
    if (stop.type != SC_CONTROL_MSG_TYPE_YZ_KEYBOARD_ONLY || stop.keyboard_only.on
            || sc_control_msg_serialize(&stop, buf) != 2 || buf[0] != 23 || buf[1] != 0) return 16;
    stop.keyboard_only.on = true;
    if (sc_control_msg_serialize(&stop, buf) != 2 || buf[1] != 1) return 17;
    SDL_Event refresh = {.type = YZ_COMMAND};
    refresh.user.code = YZ_REFRESH_VIDEO;
    yz_first_frame = true;
    sc_input_manager_handle_event(&im, &refresh);
    if (sc_vecdeque_size(&stub.queue)) return 18; // locked
    yz_locked = false;
    yz_blank = false;
    sc_input_manager_handle_event(&im, &refresh);
    if (sc_vecdeque_size(&stub.queue)) return 19; // already visible
    yz_blank = true;
    sc_input_manager_handle_event(&im, &refresh);
    if (sc_vecdeque_size(&stub.queue) != 1
            || sc_vecdeque_pop(&stub.queue).type != SC_CONTROL_MSG_TYPE_RESET_VIDEO) return 20;
    // Exercise the actual HID encoder against the in-memory queue only.
    struct sc_keyboard_uhid kb = {0};
    if (!sc_keyboard_uhid_init(&kb, &stub)) return 21;
    if (sc_vecdeque_pop(&stub.queue).type != SC_CONTROL_MSG_TYPE_UHID_CREATE) return 22;
    im.kp = &kb.key_processor;
    yz_locked = yz_keyboard = true;
    for (int pad = 0; pad < 2; ++pad) {
        for (int i = 0; i <= 10; ++i) {
            SDL_Scancode expected = i == 10 ? SDL_SCANCODE_RETURN : SDL_SCANCODE_1 + i;
            SDL_Scancode sc = !pad ? expected : i == 10 ? SDL_SCANCODE_KP_ENTER : SDL_SCANCODE_KP_1 + i;
            SDL_Event k = {.type = SDL_EVENT_KEY_DOWN};
            k.key.scancode = sc;
            k.key.mod = SDL_KMOD_NUM;
            for (int up = 0; up < 2; ++up) {
                if (up) {
                    k.type = SDL_EVENT_KEY_UP;
                    k.key.mod = 0;
                }
                sc_input_manager_handle_event(&im, &k);
                if (sc_vecdeque_size(&stub.queue) != 1) return 23;
                struct sc_control_msg out = sc_vecdeque_pop(&stub.queue);
                if (out.type != SC_CONTROL_MSG_TYPE_UHID_INPUT || out.uhid_input.id != SC_HID_ID_KEYBOARD
                        || out.uhid_input.size != 8 || out.uhid_input.data[2] != (up ? 0 : expected)
                        || out.uhid_input.data[3] != 0) return 24;
            }
        }
    }
    if (yz_mapped_keypad) return 25;
    yz_keyboard = false;
    im.kp = NULL;
    sc_cond_destroy(&stub.msg_cond);
    sc_mutex_destroy(&stub.mutex);
    sc_vecdeque_destroy(&stub.queue);
    im.screen = NULL;
    uint8_t y[128][88] = {{0}};
    AVFrame frame = {.width = 80, .height = 128, .format = AV_PIX_FMT_YUV420P,
                     .data = {&y[0][0]}, .linesize = {88}};
    if (!yz_is_blank(NULL) || !yz_is_blank(&frame)) return 2;
    memset(y, 16, sizeof(y));
    memset(y[0], 240, 8 * 88);
    memset(y[120], 240, 8 * 88);
    if (!yz_is_blank(&frame)) return 3; // black with status/navigation bars
    memset(y[57] + 19, 228, 44);
    if (yz_is_blank(&frame)) return 4; // small bright text
    memset(y, 28, sizeof(y));
    if (yz_is_blank(&frame)) return 5; // dark UI
    frame.color_range = AVCOL_RANGE_JPEG;
    memset(y, 4, sizeof(y));
    if (!yz_is_blank(&frame)) return 6;
    memset(y, 14, sizeof(y));
    if (yz_is_blank(&frame)) return 7;
    // With a null screen/keyboard the regular input handlers must not run.
    yz_enabled = true;
    const Uint32 blocked[] = {SDL_EVENT_TEXT_INPUT, SDL_EVENT_KEY_DOWN,
        SDL_EVENT_KEY_UP, SDL_EVENT_MOUSE_MOTION, SDL_EVENT_MOUSE_WHEEL,
        SDL_EVENT_MOUSE_BUTTON_DOWN, SDL_EVENT_MOUSE_BUTTON_UP,
        SDL_EVENT_FINGER_MOTION, SDL_EVENT_FINGER_DOWN, SDL_EVENT_FINGER_UP};
    for (int state = 1; state <= 3; ++state) {
        yz_blank = state & 1;
        yz_locked = state & 2;
        for (int i = 0; i < (int) ARRAY_LEN(blocked); ++i) {
            SDL_Event e = {.type = blocked[i]};
            sc_input_manager_handle_event(&im, &e);
        }
    }
    SDL_DropEvent ev = {.type = SDL_EVENT_DROP_FILE};
    const char *paths[] = {"D:\\图片 1.jpg", "D:\\视频.mp4", "D:\\应用.apk"};
    for (int i = 0; i < 3; ++i) {
        ev.data = paths[i];
        sc_input_manager_process_file(&im, &ev);
    }
    return 0;
}

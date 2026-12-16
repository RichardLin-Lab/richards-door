using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

// The phone decides whether an input is allowed. The PC also waits for a
// visible frame and an acknowledgement from its own native mirror window.
internal sealed partial class Studio {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern uint RegisterWindowMessage(string name);
    static readonly uint DisplayMessage=RegisterWindowMessage("YingZhou.DisplayPower.v1");
    const int DisplayOff=0,DisplayOn=1,PauseControl=2,ResumeControl=3,KeysOn=4,KeysOff=5,RefreshVideo=6;
    const int PromptVisible=7,PromptClear=8;
    string gate;
    bool? frameVisible,controlReady;
    bool panelOff;
    DateTime retryAt,refreshAfterUnlock;
    bool keyboardAttached,keyboardActive,keysStarting;
    bool keyboardDelivered,keyboardWriteFailed;
    DateTime keyDeadline;
    bool checkingPrompt,resumeOnFocus;
    int keyboardGeneration;
    DateTime sampleAt,verifiedUntil,checkReturnUntil;
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();

    bool ManualKeys(Device d){return InSession(d)&&gate=="LOCKED"&&keyboardActive;}
    bool KeysPending(){return keyDeadline!=DateTime.MinValue;}
    void ClearKeyboard(){
        keyboardGeneration++;
        resumeOnFocus=false;
        sampleAt=verifiedUntil=checkReturnUntil=DateTime.MinValue;
        keyDeadline=DateTime.MinValue;
        keyboardActive=keysStarting=false;
        keyboardDelivered=false;
    }
    // The overlay only reports Android's current UI state. It has no input
    // fields and never receives keystrokes. Never reuse a previous session.
    bool PromptShown(Device d){
        return ManualKeys(d)&&!panelOff&&DateTime.UtcNow<verifiedUntil;
    }
    bool CanResumeKeyboard(Device d){
        return resumeOnFocus&&!closing&&gate=="LOCKED"&&keyboardAttached&&controlReady==false
            &&!panelOff&&!keyboardActive&&!KeysPending()&&Ready()&&InSession(current)&&InSession(d);
    }
    void ResumeKeyboardIfFocused(Device d,int session,bool focused,bool visible){
        if(session!=keyboardGeneration||!CanResumeKeyboard(d)||!focused||!visible)return;
        resumeOnFocus=false;
        keyDeadline=DateTime.UtcNow.AddSeconds(2);
    }
    async void CheckPrompt(){
        var d=mirrored;
        if(checkingPrompt||(!ManualKeys(d)&&!CanResumeKeyboard(d))||closing||panelOff||DateTime.UtcNow<sampleAt)return;
        var session=keyboardGeneration;
        var owner=mirror;
        checkingPrompt=true;
        bool visible=false,focused=false;
        try{
            owner.Refresh();
            var h=owner.MainWindowHandle;
            if(h!=IntPtr.Zero&&!Opening(h)&&(h==GetForegroundWindow()||CanResumeKeyboard(d)&&DateTime.UtcNow<checkReturnUntil)){
                visible=await Task.Run(()=>Bridge.SystemPromptVisible(d.Id));
                focused=h==GetForegroundWindow();
            }
        }catch(Exception){visible=false;}
        finally{checkingPrompt=false;}
        if(closing||session!=keyboardGeneration||owner!=mirror)return;
        if(!Ready()||!InSession(current)||panelOff||gate!="LOCKED")visible=false;
        SendMirrorCommand(visible?PromptVisible:PromptClear);
        if(CanResumeKeyboard(d)){
            ResumeKeyboardIfFocused(d,session,focused,visible);
            sampleAt=DateTime.UtcNow.AddMilliseconds(focused||visible?700:250);
            if(KeysPending())SyncKeyboard();
            return;
        }
        if(!ManualKeys(d))return;
        sampleAt=DateTime.UtcNow.AddMilliseconds(850);
        verifiedUntil=visible&&focused?DateTime.UtcNow.AddSeconds(2):DateTime.MinValue;
        State();UpdateCaption();
    }
    void SyncKeyboard(){
        if(!KeysPending())return;
        if(!Ready()||!InSession(current)||gate=="UNLOCKED"||gate=="UNKNOWN"||DateTime.UtcNow>=keyDeadline){
            if(keysStarting)SendMirrorCommand(KeysOff);
            ClearKeyboard();State();
            return;
        }
        if(keysStarting||gate!="LOCKED"||!keyboardAttached||controlReady!=false||panelOff)return;
        try{
            var p=mirror;p.Refresh();
            if(p.HasExited)return;
            var h=p.MainWindowHandle;
            if(h==IntPtr.Zero)return;
            // A delayed acknowledgement must never bring the mirror to the front.
            if(Opening(h)||GetForegroundWindow()!=h)return;
            keysStarting=SendMirrorCommand(KeysOn);
        }catch(InvalidOperationException){ClearKeyboard();}
        catch(System.ComponentModel.Win32Exception){ClearKeyboard();}
    }

    bool InSession(Device d){return mirror!=null&&d!=null&&d.Id==mirroringId;}
    bool LiveControl(){return gate=="UNLOCKED"&&frameVisible==true&&controlReady==true;}
    bool CanAct(Device d){return d!=null&&d.Ready&&d.Locked==false&&d.Sleeping==false&&(!InSession(d)||LiveControl());}
    string HoldTitle(Device d){
        if(d==null)return "";
        if(d.Sleeping==true||InSession(d)&&gate=="ASLEEP")return "手机休眠中";
        if(InSession(d)&&gate=="LOCKED"&&keyboardWriteFailed)return "手机键盘连接异常";
        if(PromptShown(d))return keyboardDelivered?"按键已送达手机驱动":"手机解锁页已显示";
        if(d.Locked==true||InSession(d)&&gate=="LOCKED")return "手机已锁屏";
        if(!InSession(d))return "";
        if(gate=="UNKNOWN")return "无法确认锁屏状态";
        if(gate=="UNLOCKED"&&refreshAfterUnlock!=DateTime.MinValue&&!LiveControl())return "已解锁 · 正在恢复投屏";
        if(frameVisible==false)return gate=="UNLOCKED"?"已解锁 · 投屏画面全黑":"投屏画面全黑";
        return LiveControl()?"":"正在确认画面";
    }
    string HoldText(Device d){
        string title=HoldTitle(d);
        if(title=="手机休眠中")return "点「唤醒并投屏」继续";
        if(title=="手机解锁页已显示")return "电脑键盘已连接，解锁后自动投屏";
        if(title=="按键已送达手机驱动")return "等待手机确认解锁";
        if(title=="手机键盘连接异常")return "按键未送达，请暂停输入";
        if(title=="手机已锁屏"&&CanResumeKeyboard(d))return "切回投屏窗口后会重新确认解锁页";
        if(title=="手机已锁屏"&&!ManualKeys(d)&&InSession(d)&&gate=="LOCKED"&&keyboardAttached&&!panelOff)
            return KeysPending()?"正在连接电脑键盘":"点一下投屏窗口，重新检查键盘连接";
        if(title=="手机已锁屏")return ManualKeys(d)?"尚未确认解锁页，请先查看手机":"请在手机上解锁，投屏会自动恢复";
        if(title=="已解锁 · 正在恢复投屏")return "正在等待手机画面，无需再次解锁";
        if(title.EndsWith("投屏画面全黑"))return "操作已暂停，请在手机上检查当前页面";
        if(title=="无法确认锁屏状态")return "请检查手机连接";
        return "正在连接…";
    }
    void ResetControl(){
        keyboardAttached=keyboardWriteFailed=false;ClearKeyboard();
        gate=null;frameVisible=null;controlReady=null;
        panelOff=false;retryAt=refreshAfterUnlock=DateTime.MinValue;
    }
    bool SendMirrorCommand(int command){
        var p=mirror;
        if(p==null||DisplayMessage==0)return false;
        try{
            p.Refresh();
            if(p.HasExited)return false;
            var h=p.MainWindowHandle;
            return h!=IntPtr.Zero&&PostMessage(h,DisplayMessage,new IntPtr(command),IntPtr.Zero);
        }catch(InvalidOperationException){return false;}
        catch(System.ComponentModel.Win32Exception){return false;}
    }
    // Only an observed unlock starts this one-shot recovery. Never retry a
    // protected screen, wake the phone, or generate input on a timer.
    bool TakeVideoRefresh(DateTime now){
        if(refreshAfterUnlock==DateTime.MinValue)return false;
        if(gate!="UNLOCKED"||LiveControl()||closing){
            refreshAfterUnlock=DateTime.MinValue;return false;
        }
        if(now<refreshAfterUnlock||controlReady!=true)return false;
        refreshAfterUnlock=DateTime.MinValue;
        return true;
    }
    void SyncControl(){
        if(closing||mirror==null||mirrored==null)return;
        var now=DateTime.UtcNow;
        if(gate!=null&&controlReady!=(gate=="UNLOCKED")&&now>=retryAt){
            if(SendMirrorCommand(gate=="UNLOCKED"?ResumeControl:PauseControl))retryAt=now.AddMilliseconds(850);
        }
        if(TakeVideoRefresh(now)){
            SendMirrorCommand(RefreshVideo);
            State();UpdateCaption();
        }
        SyncKeyboard();
    }
    static bool StatusLine(string s){
        return s!=null&&(s.StartsWith("[server] YZ_",StringComparison.Ordinal)||
            s.StartsWith("YZ_KEYS ",StringComparison.Ordinal)||
            s.StartsWith("YZ_FRAME ",StringComparison.Ordinal)||s.StartsWith("YZ_CONTROL ",StringComparison.Ordinal));
    }
    void ApplyGate(Device d){
        if(d==null||gate==null)return;
        d.Sleeping=gate=="UNKNOWN"?(bool?)null:gate=="ASLEEP";
        d.Locked=gate=="LOCKED"?true:gate=="UNLOCKED"?false:(bool?)null;
    }
    void ReceiveStatus(Process owner,string line){
        if(owner!=mirror||closing||mirrored==null)return;
        switch(line){
            case "[server] YZ_GUARD ASLEEP":case "[server] YZ_GUARD LOCKED":
            case "[server] YZ_GUARD UNKNOWN":case "[server] YZ_GUARD UNLOCKED":
                string previous=gate;
                gate=line.Substring(line.LastIndexOf(' ')+1);
                if(gate!="LOCKED")keyboardWriteFailed=false;
                if(gate!="UNLOCKED")refreshAfterUnlock=DateTime.MinValue;
                else if(previous=="LOCKED"||previous=="ASLEEP")
                    refreshAfterUnlock=DateTime.UtcNow.AddMilliseconds(1200);
                if(gate!="LOCKED"&&(keyboardActive||keysStarting||resumeOnFocus)){
                    if(keyboardActive||keysStarting)SendMirrorCommand(KeysOff);
                    ClearKeyboard();
                }
                controlReady=null;retryAt=DateTime.MinValue;
                ApplyGate(mirrored);if(InSession(current))ApplyGate(current);
                break;
            case "[server] YZ_KEYS ATTACHED":keyboardAttached=true;break;
            case "YZ_KEYS RECHECK":
                if(gate=="LOCKED"&&InSession(current)&&keyboardAttached&&!panelOff
                        &&!keyboardActive&&!KeysPending()&&controlReady==false){
                    resumeOnFocus=true;
                    sampleAt=DateTime.MinValue;
                }
                break;
            case "YZ_KEYS BLUR":
                if(ManualKeys(mirrored)||keysStarting){
                    bool confirmed=PromptShown(mirrored);
                    ClearKeyboard();
                    resumeOnFocus=gate=="LOCKED"&&InSession(current)&&!panelOff;
                    if(resumeOnFocus&&confirmed)checkReturnUntil=DateTime.UtcNow.AddSeconds(15);
                }
                break;
            case "YZ_KEYS REJOIN":
                if(CanResumeKeyboard(mirrored)){
                    ClearKeyboard();
                    keyDeadline=DateTime.UtcNow.AddSeconds(2);
                    keysStarting=true;
                }else if(!keysStarting){
                    SendMirrorCommand(KeysOff);ClearKeyboard();
                }
                break;
            case "[server] YZ_KEYS ON":
                if(!keysStarting||gate!="LOCKED"||!InSession(current)){SendMirrorCommand(KeysOff);ClearKeyboard();break;}
                ClearKeyboard();keyboardWriteFailed=false;keyboardActive=true;break;
            case "[server] YZ_KEYS DELIVERED":
                if(ManualKeys(mirrored))keyboardDelivered=true;
                break;
            case "[server] YZ_KEYS WRITE_FAILED":
                if(ManualKeys(mirrored)){
                    SendMirrorCommand(KeysOff);ClearKeyboard();keyboardWriteFailed=true;
                }
                break;
            case "YZ_KEYS UNAVAILABLE":case "[server] YZ_KEYS DENIED":
                SendMirrorCommand(KeysOff);ClearKeyboard();break;
            case "[server] YZ_KEYS ENDED":
                SendMirrorCommand(KeysOff);ClearKeyboard();break;
            case "[server] YZ_KEYS OFF":
                if(!keysStarting&&!resumeOnFocus)ClearKeyboard();break;
            case "YZ_FRAME VISIBLE":frameVisible=true;break;
            case "YZ_FRAME BLACK":frameVisible=false;break;
            case "YZ_CONTROL READY":controlReady=true;break;
            case "YZ_CONTROL PAUSED":controlReady=false;break;
            case "[server] YZ_DISPLAY ON":case "[server] YZ_DISPLAY OFF":
                panelOff=line.EndsWith(" OFF",StringComparison.Ordinal);
                if(panelOff)resumeOnFocus=false;
                Tell(panelOff?"只关闭了手机屏幕，电脑投屏继续":"已请求点亮手机屏幕");break;
            case "[server] YZ_DISPLAY FAILED":
                Tell("手机未能切换实体屏幕，请在手机上检查");break;
            default:return;
        }
        SyncControl();State();UpdateCaption();
    }
}


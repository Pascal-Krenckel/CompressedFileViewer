// Compiled into the native DLL. Shows an error message if .NET or the managed DLL can't be loaded.
// Without this file Notepad++ would just crash, and nobody would know why.
#define WIN32_LEAN_AND_MEAN
#include <Windows.h>
#include <wchar.h>
#include <dnne.h>

#pragma comment(lib, "User32.lib")

static void show_error(enum failure_type type, int error_code, const wchar_t* consequence)
{
    static const wchar_t* reason;
    static wchar_t path[1024];
    static wchar_t text[2560];
    HMODULE module = NULL;

    // Error codes: https://github.com/dotnet/runtime/blob/main/docs/design/features/host-error-codes.md
    switch ((unsigned int)error_code)
    {
    case 0x80008083: // CoreHostLibMissingFailure
    case 0x80008096: // FrameworkMissingFailure
        reason = L"The .NET Desktop Runtime this plugin needs is not installed. It has to have the same architecture (x64 or x86) as Notepad++.";
        break;
    case 0x80008093: // InvalidConfigFile
        reason = L"The .runtimeconfig.json file of the plugin is missing or invalid. Copy all files of the plugin into its folder.";
        break;
    case 0x8000809c: // FrameworkCompatFailure
    case 0x800080a5: // CoreHostIncompatibleConfig
        reason = L"Another plugin has already loaded a .NET version that doesn't fit this plugin. Notepad++ can only load one .NET version for all plugins. Build all plugins for the same .NET version, or set \"rollForward\": \"LatestMajor\" in all .runtimeconfig.json files.";
        break;
    default:
        reason = type == failure_load_runtime ? L".NET could not be started." : L"A DLL of the plugin is missing or damaged. Copy all files of the plugin into its folder.";
        break;
    }

    GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, (LPCWSTR)&reason, &module);
    GetModuleFileNameW(module, path, 1024);
    path[1023] = L'\0';
    _snwprintf(text, 2559, L"This plugin could not be loaded:\n%ls\n\n%ls\n\nError code: 0x%08X\n\n%ls", path, reason, (unsigned int)error_code, consequence);
    MessageBoxW(NULL, text, L"Notepad++ plugin error", MB_OK | MB_ICONERROR | MB_TASKMODAL | MB_SETFOREGROUND);
}

// The first function that Notepad++ calls. If it returns FALSE, Notepad++ skips the plugin instead of crashing.
__declspec(dllexport) BOOL __cdecl isUnicode(void)
{
    int error_code = try_preload_runtime();
    if (error_code < 0)
    {
        show_error(failure_load_runtime, error_code, L"Notepad++ now skips this plugin. It will say that this is an ANSI plugin and offer to remove it. Choose No to keep the plugin.");
        return FALSE;
    }
    return TRUE;
}

// DNNE calls this if an exported function can't be loaded and ends the process afterwards.
DNNE_EXTERN_C DNNE_API void dnne_abort(enum failure_type type, int error_code)
{
    show_error(type, error_code, L"Notepad++ has to close now. Fix the problem or remove the plugin's folder before you start it again.");
}

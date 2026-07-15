#include <windows.h>
#include <winhttp.h>
#include <bcrypt.h>
#include <shellapi.h>
#include <wchar.h>
#include <string.h>

#define MANAGER_URL L"https://github.com/biandeshen/hermes-anywhere/releases/download/v0.3.0/HermesAnywhere.exe"
#define MANAGER_FILE L"HermesAnywhere.exe"

static const BYTE EXPECTED_SHA256[32] = {
    0xaf,0xe8,0xf0,0xce,0x56,0x15,0xbb,0x45,0xde,0xae,0x45,0x09,0x73,0xa7,0xa9,0x94,
    0xaa,0x58,0x59,0xbd,0xac,0xce,0x0f,0x20,0x3f,0x33,0x0b,0x9a,0x41,0x83,0xcc,0x57
};

static void message(const wchar_t *text, UINT flags) {
    MessageBoxW(NULL, text, L"Hermes Anywhere Bootstrap", flags | MB_SETFOREGROUND);
}

static BOOL join_app_path(wchar_t *output, DWORD capacity, const wchar_t *name) {
    DWORD length = GetModuleFileNameW(NULL, output, capacity);
    if (!length || length >= capacity) return FALSE;
    while (length && output[length - 1] != L'\\' && output[length - 1] != L'/') length--;
    if (length + (DWORD)wcslen(name) + 1 >= capacity) return FALSE;
    wcscpy_s(output + length, capacity - length, name);
    return TRUE;
}

static BOOL verify_sha256(const wchar_t *path) {
    BOOL ok = FALSE;
    HANDLE file = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ, NULL, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, NULL);
    BCRYPT_ALG_HANDLE algorithm = NULL;
    BCRYPT_HASH_HANDLE hash = NULL;
    BYTE *object = NULL;
    BYTE digest[32];
    DWORD object_size = 0, result = 0;
    BYTE buffer[131072];

    if (file == INVALID_HANDLE_VALUE) return FALSE;
    if (BCryptOpenAlgorithmProvider(&algorithm, BCRYPT_SHA256_ALGORITHM, NULL, 0) < 0) goto cleanup;
    if (BCryptGetProperty(algorithm, BCRYPT_OBJECT_LENGTH, (PUCHAR)&object_size, sizeof(object_size), &result, 0) < 0) goto cleanup;
    object = (BYTE *)HeapAlloc(GetProcessHeap(), 0, object_size);
    if (!object || BCryptCreateHash(algorithm, &hash, object, object_size, NULL, 0, 0) < 0) goto cleanup;

    for (;;) {
        DWORD read = 0;
        if (!ReadFile(file, buffer, sizeof(buffer), &read, NULL)) goto cleanup;
        if (!read) break;
        if (BCryptHashData(hash, buffer, read, 0) < 0) goto cleanup;
    }
    if (BCryptFinishHash(hash, digest, sizeof(digest), 0) < 0) goto cleanup;
    ok = (memcmp(digest, EXPECTED_SHA256, sizeof(digest)) == 0);

cleanup:
    if (hash) BCryptDestroyHash(hash);
    if (algorithm) BCryptCloseAlgorithmProvider(algorithm, 0);
    if (object) HeapFree(GetProcessHeap(), 0, object);
    CloseHandle(file);
    return ok;
}

static BOOL download_manager(const wchar_t *destination) {
    BOOL ok = FALSE;
    URL_COMPONENTS parts = {0};
    wchar_t host[256], path[2048];
    HINTERNET session = NULL, connection = NULL, request = NULL;
    HANDLE file = INVALID_HANDLE_VALUE;
    wchar_t temporary[MAX_PATH * 4] = {0};

    parts.dwStructSize = sizeof(parts);
    parts.lpszHostName = host; parts.dwHostNameLength = ARRAYSIZE(host);
    parts.lpszUrlPath = path; parts.dwUrlPathLength = ARRAYSIZE(path);
    if (!WinHttpCrackUrl(MANAGER_URL, 0, 0, &parts)) goto cleanup;
    if (swprintf_s(temporary, ARRAYSIZE(temporary), L"%s.download", destination) < 0) goto cleanup;

    session = WinHttpOpen(L"HermesAnywhereBootstrap/0.4", WINHTTP_ACCESS_TYPE_AUTOMATIC_PROXY, NULL, NULL, 0);
    if (!session) goto cleanup;
    connection = WinHttpConnect(session, host, parts.nPort, 0);
    if (!connection) goto cleanup;
    request = WinHttpOpenRequest(connection, L"GET", path, NULL, WINHTTP_NO_REFERER,
        WINHTTP_DEFAULT_ACCEPT_TYPES, WINHTTP_FLAG_SECURE);
    if (!request || !WinHttpSendRequest(request, WINHTTP_NO_ADDITIONAL_HEADERS, 0,
        WINHTTP_NO_REQUEST_DATA, 0, 0, 0) || !WinHttpReceiveResponse(request, NULL)) goto cleanup;

    DWORD status = 0, status_size = sizeof(status);
    if (!WinHttpQueryHeaders(request, WINHTTP_QUERY_STATUS_CODE | WINHTTP_QUERY_FLAG_NUMBER,
        WINHTTP_HEADER_NAME_BY_INDEX, &status, &status_size, WINHTTP_NO_HEADER_INDEX) || status != 200) goto cleanup;

    file = CreateFileW(temporary, GENERIC_WRITE, 0, NULL, CREATE_ALWAYS,
        FILE_ATTRIBUTE_NORMAL | FILE_FLAG_SEQUENTIAL_SCAN, NULL);
    if (file == INVALID_HANDLE_VALUE) goto cleanup;
    for (;;) {
        BYTE buffer[131072];
        DWORD received = 0, written = 0;
        if (!WinHttpReadData(request, buffer, sizeof(buffer), &received)) goto cleanup;
        if (!received) break;
        if (!WriteFile(file, buffer, received, &written, NULL) || written != received) goto cleanup;
    }
    CloseHandle(file); file = INVALID_HANDLE_VALUE;
    if (!verify_sha256(temporary)) goto cleanup;
    if (!MoveFileExW(temporary, destination, MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH)) goto cleanup;
    ok = TRUE;

cleanup:
    if (file != INVALID_HANDLE_VALUE) CloseHandle(file);
    if (!ok && temporary[0]) DeleteFileW(temporary);
    if (request) WinHttpCloseHandle(request);
    if (connection) WinHttpCloseHandle(connection);
    if (session) WinHttpCloseHandle(session);
    return ok;
}

int WINAPI wWinMain(HINSTANCE instance, HINSTANCE previous, PWSTR command_line, int show) {
    (void)instance; (void)previous; (void)command_line; (void)show;
    int argument_count = 0;
    LPWSTR *arguments = CommandLineToArgvW(GetCommandLineW(), &argument_count);
    if (arguments && argument_count == 3 && wcscmp(arguments[1], L"--verify-only") == 0) {
        BOOL verified = verify_sha256(arguments[2]);
        LocalFree(arguments);
        return verified ? 0 : 5;
    }
    if (arguments) LocalFree(arguments);

    wchar_t manager[MAX_PATH * 4] = {0};
    if (!join_app_path(manager, ARRAYSIZE(manager), MANAGER_FILE)) {
        message(L"Cannot determine the bootstrap directory.", MB_ICONERROR);
        return 1;
    }

    if (!verify_sha256(manager)) {
        if (GetFileAttributesW(manager) != INVALID_FILE_ATTRIBUTES) {
            message(L"The existing manager does not match the pinned trusted version. It will not be executed.", MB_ICONERROR);
            return 2;
        }
        if (MessageBoxW(NULL,
            L"Download the verified Hermes Anywhere manager into this folder?\n\nNo files will be written to AppData.",
            L"Hermes Anywhere Bootstrap", MB_YESNO | MB_ICONINFORMATION | MB_SETFOREGROUND) != IDYES) return 0;
        if (!download_manager(manager)) {
            message(L"Download failed or SHA-256 verification did not match. No manager was installed.", MB_ICONERROR);
            return 3;
        }
    }

    if ((INT_PTR)ShellExecuteW(NULL, L"open", manager, NULL, NULL, SW_SHOWNORMAL) <= 32) {
        message(L"The verified manager could not be started.", MB_ICONERROR);
        return 4;
    }
    return 0;
}

## What changed / 改了什么

<!-- Describe the user-visible and technical change. -->

## Why / 为什么

<!-- Explain the problem and intended outcome. -->

## Validation / 验证

- [ ] `dotnet build -c Release`
- [ ] Installer self-test
- [ ] Portable compatibility test when launcher/runtime integration changed
- [ ] Three-attempt cold-start test when startup behavior changed
- [ ] Documentation and third-party notices reviewed

## Safety / 安全边界

- [ ] No credentials, chats, logs, personal bundle data, or private signing keys
- [ ] Removable-drive behavior is preserved
- [ ] Network and file-writing consequences remain visible to users

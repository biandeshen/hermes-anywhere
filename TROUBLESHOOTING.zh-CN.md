# Hermes Anywhere 故障排查

## Hermes 启动失败

先运行“便携性诊断”，不要只根据进程是否存在判断成功。
真正就绪时，本次 `workspace\hermes-home\logs\desktop.log` 中应出现
`HERMES_DASHBOARD_READY`，且不应出现新的 `backend exited`。

## EPIPE: broken pipe

启动器不应强制启用 `ELECTRON_ENABLE_LOGGING=1`，Hermes 也不应继承即将关闭的
控制台管道。使用便携修复后重新诊断。

## HERMES_WEB_DIST 目录不存在

Electron 能读取 `app.asar\dist`，但 Python 后台不能把 ASAR 虚拟路径当作普通目录。
便携包需要把包内 Web UI 提取到真实的 `Hermes\resources\web-dist`，并设置
`HERMES_DESKTOP_WEB_DIST` 指向该目录。不需要联网重新构建 Web UI。

## 移动 U 盘后 Python 路径失效

点击“修复便携环境”，等 PowerShell 窗口完成后重新运行诊断。
不要手工全盘扫描虚拟环境内的二进制文件。

## 61 KB 启动器无法下载

当 GitHub 仓库为私有时，没有仓库权限的电脑无法匿名下载 Release。
这不是哈希失败；需要先确定合规的公共下载源或保持授权用户分发。


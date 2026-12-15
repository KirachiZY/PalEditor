@if "%~1"=="" goto skip

@rem 兼容旧手动调用。编辑器已改走 PakPacker（纯英文工作区），
@rem 若安装路径含中文，请用编辑器内导出，勿直接对本 bat 传中文路径。
@setlocal enableextensions
@pushd %~dp0
@echo "%~1\*.*" "..\..\..\*.*" >filelist.txt
@if not "%~2"=="" (
    .\UnrealPak.exe "%~2" -create=filelist.txt
) else (
    .\UnrealPak.exe "%~1.pak" -create=filelist.txt
)
@popd

:skip

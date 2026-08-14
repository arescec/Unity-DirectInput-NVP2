#pragma once

#define WIN32_LEAN_AND_MEAN
// Windows Header Files
#include <windows.h>
#include <oleauto.h>
#pragma comment(lib, "oleaut32.lib")

// C++ Includes
#include <vector>
#include <string>
#include <map>

// DirectInput
#define DIRECTINPUT_VERSION 0x0800
#include <dinput.h>
#pragma comment(lib, "dinput8.lib")
#pragma comment(lib, "dxguid.lib")

//#include <dbt.h> // Device Change Events

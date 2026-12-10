var EloraSDKLibrary = {
    EloraSDK_Select: function (platformPointer) {
        var bridges = Module.EloraSDKBridges || {};
        var bridge = bridges[UTF8ToString(platformPointer)];
        Module.EloraSDK = typeof bridge !== 'undefined' ? bridge : null;
        return Module.EloraSDK !== null ? 1 : 0;
    },

    EloraSDK_IsAvailable: function () {
        return typeof Module.EloraSDK !== 'undefined' && Module.EloraSDK !== null ? 1 : 0;
    },

    EloraSDK_Register: function (callbackPointer) {
        if (typeof Module.EloraSDK === 'undefined' || Module.EloraSDK === null) {
            return;
        }

        Module.EloraSDK.register(callbackPointer);
    },

    EloraSDK_Call: function (modulePointer, actionPointer, payloadPointer, requestId) {
        if (typeof Module.EloraSDK === 'undefined' || Module.EloraSDK === null) {
            return;
        }

        Module.EloraSDK.call(UTF8ToString(modulePointer), UTF8ToString(actionPointer), UTF8ToString(payloadPointer), requestId);
    },

    EloraSDK_Query: function (modulePointer, actionPointer, payloadPointer) {
        var result = '{"code":1,"message":"bridge unavailable"}';

        if (typeof Module.EloraSDK !== 'undefined' && Module.EloraSDK !== null) {
            result = Module.EloraSDK.query(UTF8ToString(modulePointer), UTF8ToString(actionPointer), UTF8ToString(payloadPointer));
        }

        var size = lengthBytesUTF8(result) + 1;
        var buffer = _malloc(size);
        stringToUTF8(result, buffer, size);
        return buffer;
    },

    EloraSDK_BlockInput: function (blocked) {
        var page = window.ELORASDK_PAGE;

        if (page && typeof page.blockInput === 'function') {
            page.blockInput(blocked === 1);
        }
    },


};

mergeInto(LibraryManager.library, EloraSDKLibrary);

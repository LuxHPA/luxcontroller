// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace LuxController.App;

/// <summary>
/// Gives the keys of the web view of macOS to the pages first, as Safari does: a page that takes Command+A selects its
/// tracks, and one that leaves it there gets the command of the menu. The view of the library runs the commands of the
/// text by itself before the pages see the key
/// </summary>
[SupportedOSPlatform("macos")]
public static class PageKeys
{
    #region Constants

    /// <summary>
    /// The library of the Objective-C runtime
    /// </summary>
    private const string RUNTIME = "/usr/lib/libobjc.dylib";

    #endregion

    #region Public methods

    /// <summary>
    /// Puts back the handling of the keys of <c>WKWebView</c> in the class of a view derived from it
    /// </summary>
    /// <param name="view">The view</param>
    public static void GiveToPage(IntPtr view)
    {
        IntPtr performKeyEquivalent = RegisterName("performKeyEquivalent:");
        ReplaceMethod(GetClassOf(view), performKeyEquivalent, GetMethodImplementation(GetClass("WKWebView"), performKeyEquivalent), "B@:@");
    }

    #endregion

    #region Private methods

    /// <summary>
    /// <c>sel_registerName</c>
    /// </summary>
    /// <param name="name">The name of a method</param>
    /// <returns>Its selector</returns>
    [DllImport(RUNTIME, EntryPoint = "sel_registerName")]
    private static extern IntPtr RegisterName([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    /// <summary>
    /// <c>objc_getClass</c>
    /// </summary>
    /// <param name="name">The name of a class</param>
    /// <returns>The class</returns>
    [DllImport(RUNTIME, EntryPoint = "objc_getClass")]
    private static extern IntPtr GetClass([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    /// <summary>
    /// <c>object_getClass</c>
    /// </summary>
    /// <param name="instance">An object</param>
    /// <returns>Its class</returns>
    [DllImport(RUNTIME, EntryPoint = "object_getClass")]
    private static extern IntPtr GetClassOf(IntPtr instance);

    /// <summary>
    /// <c>class_getMethodImplementation</c>
    /// </summary>
    /// <param name="type">A class</param>
    /// <param name="selector">The selector of a method</param>
    /// <returns>The implementation of the class</returns>
    [DllImport(RUNTIME, EntryPoint = "class_getMethodImplementation")]
    private static extern IntPtr GetMethodImplementation(IntPtr type, IntPtr selector);

    /// <summary>
    /// <c>class_replaceMethod</c>
    /// </summary>
    /// <param name="type">A class</param>
    /// <param name="selector">The selector of a method</param>
    /// <param name="implementation">Its implementation from now on</param>
    /// <param name="types">The types of its result and of its parameters</param>
    /// <returns>The implementation so far</returns>
    [DllImport(RUNTIME, EntryPoint = "class_replaceMethod")]
    private static extern IntPtr ReplaceMethod(IntPtr type, IntPtr selector, IntPtr implementation, [MarshalAs(UnmanagedType.LPUTF8Str)] string types);

    #endregion
}

using System;
using System.Diagnostics;
using System.Drawing;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace More_Fps
{
    public static class GpuBenchmark
    {
        // ==========================================
        // WIN32 GDI & OPENGL DONANIM (GPU) P/INVOKE
        // ==========================================
        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern int ChoosePixelFormat(IntPtr hdc, [In] ref PIXELFORMATDESCRIPTOR ppfd);

        [DllImport("gdi32.dll")]
        private static extern bool SetPixelFormat(IntPtr hdc, int iPixelFormat, ref PIXELFORMATDESCRIPTOR ppfd);

        [DllImport("gdi32.dll")]
        private static extern int DescribePixelFormat(IntPtr hdc, int iPixelFormat, uint nBytes, ref PIXELFORMATDESCRIPTOR ppfd);

        [DllImport("gdi32.dll")]
        private static extern bool SwapBuffers(IntPtr hdc);

        [DllImport("opengl32.dll")]
        private static extern IntPtr wglCreateContext(IntPtr hdc);

        [DllImport("opengl32.dll")]
        private static extern bool wglMakeCurrent(IntPtr hdc, IntPtr hglrc);

        [DllImport("opengl32.dll")]
        private static extern bool wglDeleteContext(IntPtr hglrc);

        [DllImport("opengl32.dll")]
        private static extern IntPtr wglGetProcAddress(string lpszProc);

        [DllImport("opengl32.dll")]
        private static extern IntPtr glGetString(uint name);

        [DllImport("opengl32.dll")]
        private static extern void glViewport(int x, int y, int width, int height);

        [DllImport("opengl32.dll")]
        private static extern void glClearColor(float red, float green, float blue, float alpha);

        [DllImport("opengl32.dll")]
        private static extern void glClear(uint mask);

        [DllImport("opengl32.dll")]
        private static extern void glBegin(uint mode);

        [DllImport("opengl32.dll")]
        private static extern void glEnd();

        [DllImport("opengl32.dll")]
        private static extern void glVertex2f(float x, float y);

        [DllImport("opengl32.dll")]
        private static extern void glVertex3f(float x, float y, float z);

        [DllImport("opengl32.dll")]
        private static extern void glColor4f(float red, float green, float blue, float alpha);

        [DllImport("opengl32.dll")]
        private static extern void glFinish();

        [DllImport("opengl32.dll")]
        private static extern void glEnable(uint cap);

        [DllImport("opengl32.dll")]
        private static extern void glBlendFunc(uint sfactor, uint dfactor);

        private const uint GL_COLOR_BUFFER_BIT = 0x00004000;
        private const uint GL_DEPTH_BUFFER_BIT = 0x00000100;
        private const uint GL_QUADS = 0x0007;
        private const uint GL_TRIANGLES = 0x0004;
        private const uint GL_BLEND = 0x0BE2;
        private const uint GL_SRC_ALPHA = 0x0302;
        private const uint GL_ONE_MINUS_SRC_ALPHA = 0x0303;
        private const uint GL_VENDOR = 0x1F00;
        private const uint GL_RENDERER = 0x1F01;
        private const uint GL_VERSION = 0x1F02;
        private const uint GL_FRAGMENT_SHADER = 0x8B30;
        private const uint GL_VERTEX_SHADER = 0x8B31;
        private const uint GL_COMPILE_STATUS = 0x8B81;
        private const uint GL_LINK_STATUS = 0x8B82;

        private const uint PFD_DRAW_TO_WINDOW = 0x00000004;
        private const uint PFD_SUPPORT_OPENGL = 0x00000020;
        private const uint PFD_DOUBLEBUFFER = 0x00000001;
        private const uint PFD_GENERIC_FORMAT = 0x00000040;
        private const uint PFD_GENERIC_ACCELERATED = 0x00001000;
        private const byte PFD_TYPE_RGBA = 0;
        private const byte PFD_MAIN_PLANE = 0;

        [StructLayout(LayoutKind.Sequential)]
        private struct PIXELFORMATDESCRIPTOR
        {
            public ushort nSize;
            public ushort nVersion;
            public uint dwFlags;
            public byte iPixelType;
            public byte cColorBits;
            public byte cRedBits;
            public byte cRedShift;
            public byte cGreenBits;
            public byte cGreenShift;
            public byte cBlueBits;
            public byte cBlueShift;
            public byte cAlphaBits;
            public byte cAlphaShift;
            public byte cAccumBits;
            public byte cAccumRedBits;
            public byte cAccumGreenBits;
            public byte cAccumBlueBits;
            public byte cAccumAlphaBits;
            public byte cDepthBits;
            public byte cStencilBits;
            public byte cAuxBuffers;
            public byte iLayerType;
            public byte bReserved;
            public uint dwLayerMask;
            public uint dwVisibleMask;
            public uint dwDamageMask;
        }

        // GLSL Shader & VSync WGL Temsilcileri (Doğrudan GPU çekirdeklerinde çalışır)
        private delegate bool wglSwapIntervalEXTDel(int interval);
        private delegate uint glCreateShaderDel(uint type);
        private delegate void glShaderSourceDel(uint shader, int count, string[] @string, int[] length);
        private delegate void glCompileShaderDel(uint shader);
        private delegate void glGetShaderivDel(uint shader, uint pname, out int @params);
        private delegate uint glCreateProgramDel();
        private delegate void glAttachShaderDel(uint program, uint shader);
        private delegate void glLinkProgramDel(uint program);
        private delegate void glGetProgramivDel(uint program, uint pname, out int @params);
        private delegate void glUseProgramDel(uint program);
        private delegate int glGetUniformLocationDel(uint program, string name);
        private delegate void glUniform1fDel(int location, float v0);
        private delegate void glUniform2fDel(int location, float v0, float v1);
        private delegate void glDeleteProgramDel(uint program);
        private delegate void glDeleteShaderDel(uint shader);

        public static string LastGpuRendererName { get; private set; } = "";

        /// <summary>
        /// Aygıt Yöneticisinde ekran kartının etkin olup olmadığını ve sürücüsünün çalıştığını doğrular.
        /// GPU devre dışı bırakılmışsa (ErrorCode != 0) veya Microsoft Temel Görüntü Bağdaştırıcısı ise hata fırlatır.
        /// </summary>
        private static void EnsureHardwareGpuIsEnabled()
        {
            bool hasActiveHardwareGpu = false;
            bool hasDisabledGpu = false;

            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name, ConfigManagerErrorCode FROM Win32_VideoController"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string name = obj["Name"]?.ToString().Trim() ?? "";
                        int errorCode = obj["ConfigManagerErrorCode"] != null ? Convert.ToInt32(obj["ConfigManagerErrorCode"]) : -1;

                        // ErrorCode 22 = Aygıt Yöneticisinden devre dışı bırakılmış GPU
                        if (errorCode != 0)
                        {
                            hasDisabledGpu = true;
                            continue;
                        }

                        bool isBasicAdapter = name.IndexOf("Microsoft Basic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              name.IndexOf("Temel Görüntü", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              name.IndexOf("Standard VGA", StringComparison.OrdinalIgnoreCase) >= 0;

                        if (!string.IsNullOrWhiteSpace(name) && !isBasicAdapter)
                        {
                            hasActiveHardwareGpu = true;
                        }
                    }
                }
            }
            catch { }

            if (!hasActiveHardwareGpu)
            {
                if (hasDisabledGpu)
                {
                    throw new InvalidOperationException("Ekran kartınız (GPU) Aygıt Yöneticisi'nde devre dışı bırakılmış! GPU Benchmark yapmak için ekran kartınızı etkinleştirin.");
                }
                throw new InvalidOperationException("Sistemde aktif bir donanım ekran kartı (GPU) veya yüklü GPU sürücüsü bulunamadı!");
            }
        }

        /// <summary>
        /// Gerçek Donanım OpenGL + GLSL Fragment Shader (Raymarching & Volumetrik Işıklandırma)
        /// penceresi açarak fiziksel GPU'nun 3D çekirdeklerini %95-%100 yüke sokar ve gerçek GPU puanı hesaplar.
        /// </summary>
        public static async Task<long> RunGpuTestAsync(Action<int> onRemainingSecondsChanged = null, int durationSeconds = 6)
        {
            if (durationSeconds < 3) durationSeconds = 6;

            // 1. Önce Aygıt Yöneticisi üzerinden GPU'nun devre dışı olmadığını doğrula
            EnsureHardwareGpuIsEnabled();

            // 2. Özel OpenGL 3D Render Penceresi üzerinde gerçek GPU Shader yükünü çalıştır
            return await Task.Run(() => RunHardwareOpenGlBenchmarkWindow(onRemainingSecondsChanged, durationSeconds));
        }

        private static long RunHardwareOpenGlBenchmarkWindow(Action<int> onRemainingSecondsChanged, int durationSeconds)
        {
            int renderWidth = 1280;
            int renderHeight = 720;

            using (Form benchWindow = new Form())
            {
                benchWindow.Text = "More_Fps — Gerçek Zamanlı 3D GPU Shader Benchmark";
                benchWindow.ClientSize = new Size(960, 540);
                benchWindow.StartPosition = FormStartPosition.CenterScreen;
                benchWindow.FormBorderStyle = FormBorderStyle.FixedDialog;
                benchWindow.MaximizeBox = false;
                benchWindow.MinimizeBox = false;
                benchWindow.TopMost = true;
                benchWindow.BackColor = Color.Black;

                benchWindow.Show();
                Application.DoEvents();

                IntPtr hWnd = benchWindow.Handle;
                IntPtr hdc = GetDC(hWnd);
                IntPtr hglrc = IntPtr.Zero;

                uint shaderProgram = 0;
                uint vertShader = 0;
                uint fragShader = 0;

                glDeleteProgramDel glDeleteProgram = null;
                glDeleteShaderDel glDeleteShader = null;

                try
                {
                    PIXELFORMATDESCRIPTOR pfd = new PIXELFORMATDESCRIPTOR
                    {
                        nSize = (ushort)Marshal.SizeOf(typeof(PIXELFORMATDESCRIPTOR)),
                        nVersion = 1,
                        dwFlags = PFD_DRAW_TO_WINDOW | PFD_SUPPORT_OPENGL | PFD_DOUBLEBUFFER,
                        iPixelType = PFD_TYPE_RGBA,
                        cColorBits = 32,
                        cAlphaBits = 8,
                        cDepthBits = 24,
                        cStencilBits = 8,
                        iLayerType = PFD_MAIN_PLANE
                    };

                    int pixelFormat = ChoosePixelFormat(hdc, ref pfd);
                    if (pixelFormat == 0 || !SetPixelFormat(hdc, pixelFormat, ref pfd))
                    {
                        throw new InvalidOperationException("Donanım OpenGL piksel formatı başlatılamadı.");
                    }

                    // Seçilen formatın yazılım (CPU) emülasyonu olmadığını doğrula
                    PIXELFORMATDESCRIPTOR actualPfd = new PIXELFORMATDESCRIPTOR();
                    DescribePixelFormat(hdc, pixelFormat, (uint)Marshal.SizeOf(typeof(PIXELFORMATDESCRIPTOR)), ref actualPfd);
                    bool isSoftwareFallback = (actualPfd.dwFlags & PFD_GENERIC_FORMAT) != 0 &&
                                              (actualPfd.dwFlags & PFD_GENERIC_ACCELERATED) == 0;

                    if (isSoftwareFallback)
                    {
                        throw new InvalidOperationException("Donanım hızlandırmalı GPU bulunamadı (Yazılım/CPU emülasyonu reddedildi). Lütfen ekran kartınızı etkinleştirin.");
                    }

                    hglrc = wglCreateContext(hdc);
                    if (hglrc == IntPtr.Zero || !wglMakeCurrent(hdc, hglrc))
                    {
                        throw new InvalidOperationException("Donanım GPU OpenGL bağlamı (Context) oluşturulamadı.");
                    }

                    string vendor = PtrToStringUtf8(glGetString(GL_VENDOR));
                    string renderer = PtrToStringUtf8(glGetString(GL_RENDERER));
                    LastGpuRendererName = $"{vendor} - {renderer}".Trim(' ', '-');

                    // Eğer Windows "GDI Generic" veya "Microsoft Basic" yazılım sürücüsüne düştüyse testi reddet!
                    if (string.IsNullOrWhiteSpace(renderer) ||
                        renderer.IndexOf("GDI Generic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        renderer.IndexOf("Microsoft Basic", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        throw new InvalidOperationException($"Aktif donanım GPU bulunamadı (Algılanan: {renderer}). Ekran kartınız devre dışı bırakılmış olabilir!");
                    }

                    // VSync'i kapat (0) ki GPU 60 FPS'e kilitlenmesin, %100 tam güçte çalışsın
                    IntPtr swapIntervalPtr = wglGetProcAddress("wglSwapIntervalEXT");
                    if (swapIntervalPtr != IntPtr.Zero)
                    {
                        var wglSwapIntervalEXT = Marshal.GetDelegateForFunctionPointer<wglSwapIntervalEXTDel>(swapIntervalPtr);
                        wglSwapIntervalEXT(0);
                    }

                    // GLSL Shader Fonksiyonlarını GPU Sürücüsünden Yükle
                    var glCreateShader = GetGlProc<glCreateShaderDel>("glCreateShader");
                    var glShaderSource = GetGlProc<glShaderSourceDel>("glShaderSource");
                    var glCompileShader = GetGlProc<glCompileShaderDel>("glCompileShader");
                    var glGetShaderiv = GetGlProc<glGetShaderivDel>("glGetShaderiv");
                    var glCreateProgram = GetGlProc<glCreateProgramDel>("glCreateProgram");
                    var glAttachShader = GetGlProc<glAttachShaderDel>("glAttachShader");
                    var glLinkProgram = GetGlProc<glLinkProgramDel>("glLinkProgram");
                    var glGetProgramiv = GetGlProc<glGetProgramivDel>("glGetProgramiv");
                    var glUseProgram = GetGlProc<glUseProgramDel>("glUseProgram");
                    var glGetUniformLocation = GetGlProc<glGetUniformLocationDel>("glGetUniformLocation");
                    var glUniform1f = GetGlProc<glUniform1fDel>("glUniform1f");
                    var glUniform2f = GetGlProc<glUniform2fDel>("glUniform2f");
                    glDeleteProgram = GetGlProc<glDeleteProgramDel>("glDeleteProgram");
                    glDeleteShader = GetGlProc<glDeleteShaderDel>("glDeleteShader");

                    int uTimeLoc = -1;
                    int uResLoc = -1;
                    bool shaderCompiled = false;

                    if (glCreateShader != null && glCreateProgram != null && glUseProgram != null)
                    {
                        string vertexShaderCode = @"
#version 120
void main() {
    gl_Position = gl_Vertex;
}";
                        // Doğrudan GPU'nun Shader Çekirdeklerini (CUDA / Stream Processors) %100 yüke sokan
                        // ağır 3D Raymarching + Volumetrik Fraktal + Многоlu Işık Yansıma Fragment Shader'ı
                        string fragmentShaderCode = @"
#version 120
uniform float uTime;
uniform vec2 uResolution;

float mapScene(vec3 p) {
    vec3 q = mod(p + vec3(0.0, 0.0, uTime * 2.5), 4.0) - 2.0;
    float sphere = length(q) - 0.65;
    float gyroid = abs(dot(sin(p * 2.2 + uTime), cos(p.zxy * 2.2))) - 0.18;
    return mix(sphere, gyroid, 0.45);
}

vec3 calcNormal(vec3 p) {
    vec2 e = vec2(0.002, -0.002);
    return normalize(
        e.xyy * mapScene(p + e.xyy) +
        e.yyx * mapScene(p + e.yyx) +
        e.yxy * mapScene(p + e.yxy) +
        e.xxx * mapScene(p + e.xxx)
    );
}

void main() {
    vec2 uv = (gl_FragCoord.xy - 0.5 * uResolution.xy) / uResolution.y;
    vec3 ro = vec3(sin(uTime * 0.6) * 1.2, cos(uTime * 0.4) * 0.8, -3.0);
    vec3 rd = normalize(vec3(uv, 1.2));

    vec3 col = vec3(0.04, 0.01, 0.08);
    float t = 0.0;

    // Her piksel için ağır 96 adımlı 3D Raymarching + Trigonometrik Türbülans döngüsü
    for (int i = 0; i < 96; i++) {
        vec3 p = ro + rd * t;
        float d = mapScene(p);

        // Ekstra GPU ALU (Aritmetik Mantık Birimi) stres yükü
        float wave = sin(p.x * 3.7 + uTime) * cos(p.y * 3.7 - uTime) * sin(p.z * 3.7);
        col += vec3(0.008, 0.002, 0.006) / (0.08 + abs(d) * 12.0 + abs(wave) * 0.2);

        if (d < 0.002 || t > 24.0) {
            if (d < 0.002) {
                vec3 n = calcNormal(p);
                vec3 lightDir = normalize(vec3(sin(uTime), 1.0, cos(uTime)));
                float diff = max(dot(n, lightDir), 0.0);
                float spec = pow(max(dot(reflect(-lightDir, n), -rd), 0.0), 16.0);
                col += vec3(1.0, 0.35, 0.72) * diff * 0.6 + vec3(0.4, 0.9, 1.0) * spec * 0.5;
            }
            break;
        }
        t += d * 0.55;
    }

    gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
}";

                        vertShader = glCreateShader(GL_VERTEX_SHADER);
                        glShaderSource(vertShader, 1, new[] { vertexShaderCode }, new[] { vertexShaderCode.Length });
                        glCompileShader(vertShader);
                        glGetShaderiv(vertShader, GL_COMPILE_STATUS, out int vertStatus);

                        fragShader = glCreateShader(GL_FRAGMENT_SHADER);
                        glShaderSource(fragShader, 1, new[] { fragmentShaderCode }, new[] { fragmentShaderCode.Length });
                        glCompileShader(fragShader);
                        glGetShaderiv(fragShader, GL_COMPILE_STATUS, out int fragStatus);

                        if (vertStatus != 0 && fragStatus != 0)
                        {
                            shaderProgram = glCreateProgram();
                            glAttachShader(shaderProgram, vertShader);
                            glAttachShader(shaderProgram, fragShader);
                            glLinkProgram(shaderProgram);
                            glGetProgramiv(shaderProgram, GL_LINK_STATUS, out int linkStatus);

                            if (linkStatus != 0)
                            {
                                glUseProgram(shaderProgram);
                                uTimeLoc = glGetUniformLocation(shaderProgram, "uTime");
                                uResLoc = glGetUniformLocation(shaderProgram, "uResolution");
                                shaderCompiled = true;
                            }
                        }
                    }

                    if (!shaderCompiled)
                    {
                        throw new InvalidOperationException("GPU GLSL Shader derlenemedi! Ekran kartı sürücünüzün güncel olduğundan emin olun.");
                    }

                    renderWidth = benchWindow.ClientSize.Width;
                    renderHeight = benchWindow.ClientSize.Height;
                    glViewport(0, 0, renderWidth, renderHeight);

                    Stopwatch totalSw = Stopwatch.StartNew();
                    Stopwatch secSw = Stopwatch.StartNew();
                    long durationMs = durationSeconds * 1000L;

                    long totalFrames = 0;
                    long framesThisSec = 0;
                    int lastReportedRemaining = -1;

                    while (totalSw.ElapsedMilliseconds < durationMs && benchWindow.Visible)
                    {
                        int remaining = Math.Max(0, durationSeconds - (int)(totalSw.ElapsedMilliseconds / 1000));
                        if (remaining != lastReportedRemaining)
                        {
                            lastReportedRemaining = remaining;
                            onRemainingSecondsChanged?.Invoke(remaining);
                        }

                        float timeSec = (float)totalSw.Elapsed.TotalSeconds;

                        glClearColor(0.05f, 0.02f, 0.08f, 1.0f);
                        glClear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);

                        // Her karede 4 geçişli (Multi-Pass Supersampling) tam ekran Raymarching Shader çalıştır
                        // Bu işlem CPU'yu değil, doğrudan GPU'nun 3D / Shader işlemcilerini %95-100 yüke sokar!
                        for (int pass = 0; pass < 4; pass++)
                        {
                            glUniform1f(uTimeLoc, timeSec + pass * 0.015f);
                            glUniform2f(uResLoc, renderWidth, renderHeight);

                            glBegin(GL_QUADS);
                            glVertex2f(-1.0f, -1.0f);
                            glVertex2f(1.0f, -1.0f);
                            glVertex2f(1.0f, 1.0f);
                            glVertex2f(-1.0f, 1.0f);
                            glEnd();
                        }

                        // GPU'nun tüm shader komutlarını bitirmesini bekle ve ekrana bas (WDDM 3D motor yükünü tetikler)
                        glFinish();
                        SwapBuffers(hdc);

                        totalFrames++;
                        framesThisSec++;

                        if (secSw.ElapsedMilliseconds >= 500)
                        {
                            double currentFps = framesThisSec / secSw.Elapsed.TotalSeconds;
                            benchWindow.Text = $"GPU Benchmark: {renderer} | {currentFps:F1} FPS (Kalan: {remaining} sn)";
                            framesThisSec = 0;
                            secSw.Restart();
                        }

                        Application.DoEvents();
                    }

                    onRemainingSecondsChanged?.Invoke(0);
                    totalSw.Stop();

                    double elapsedSeconds = Math.Max(0.5, totalSw.Elapsed.TotalSeconds);
                    double avgFps = totalFrames / elapsedSeconds;

                    // Her karede 4 tam ekran Raymarching geçişi (96 adım/piksel) işlendiği için
                    // GPU'nun gerçek 3D Shader throughput'una göre puan hesapla
                    long gpuScore = (long)Math.Round(avgFps * 220.0);
                    return Math.Max(50, gpuScore);
                }
                finally
                {
                    if (shaderProgram != 0 && glDeleteProgram != null) glDeleteProgram(shaderProgram);
                    if (vertShader != 0 && glDeleteShader != null) glDeleteShader(vertShader);
                    if (fragShader != 0 && glDeleteShader != null) glDeleteShader(fragShader);

                    wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
                    if (hglrc != IntPtr.Zero) wglDeleteContext(hglrc);
                    if (hdc != IntPtr.Zero) ReleaseDC(hWnd, hdc);

                    if (!benchWindow.IsDisposed)
                    {
                        benchWindow.Close();
                    }
                }
            }
        }

        private static T GetGlProc<T>(string name) where T : class
        {
            IntPtr ptr = wglGetProcAddress(name);
            if (ptr == IntPtr.Zero) return null;
            return Marshal.GetDelegateForFunctionPointer(ptr, typeof(T)) as T;
        }

        private static string PtrToStringUtf8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return "";
            int len = 0;
            while (Marshal.ReadByte(ptr, len) != 0) len++;
            byte[] buffer = new byte[len];
            Marshal.Copy(ptr, buffer, 0, len);
            return Encoding.UTF8.GetString(buffer);
        }
    }
}
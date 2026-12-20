package org.flightpanel.deck

import android.app.Activity
import android.os.Bundle
import android.graphics.Color
import android.widget.*
import android.view.*
import android.webkit.*
import java.net.URI

class MainActivity: Activity() {
    private lateinit var panel: WebView
    override fun onCreate(saved:Bundle?) {
        super.onCreate(saved)
        val prefs=getPreferences(MODE_PRIVATE)
        val root=LinearLayout(this).apply {
            orientation=LinearLayout.VERTICAL
            setBackgroundColor(Color.rgb(7,14,17))
            fitsSystemWindows=true
        }
        val line=LinearLayout(this)
        val field=EditText(this).apply{
            hint="https://192.168.x.x:4876"
            setText(prefs.getString("url",""))
            setTextColor(Color.rgb(140,241,209))
            textSize=15f
            setSingleLine(true)
            inputType=android.text.InputType.TYPE_CLASS_TEXT or android.text.InputType.TYPE_TEXT_VARIATION_URI
        }
        line.addView(field,LinearLayout.LayoutParams(0,-2,1f))
        panel=WebView(this)
        panel.settings.apply{
            javaScriptEnabled=true
            domStorageEnabled=true
            allowFileAccess=false
            allowContentAccess=false
            mixedContentMode=WebSettings.MIXED_CONTENT_NEVER_ALLOW
        }
        panel.setBackgroundColor(Color.rgb(7,14,17))
        onBackPressedDispatcherCompat(line)
        panel.webViewClient=object:WebViewClient(){
            override fun onPageFinished(v:WebView, url:String){
                if(url.startsWith("https://"))v.evaluateJavascript("!!document.getElementById('root')"){
                    if(it=="true")line.visibility=View.GONE
                }
            }
            override fun shouldOverrideUrlLoading(v:WebView,r:WebResourceRequest)=true
        }
        line.addView(Button(this).apply{
            text="连接"
            setOnClickListener{
                val u=runCatching{URI(field.text.toString().trim())}.getOrNull()
                if(u==null||u.scheme!="https"||u.host==null||u.userInfo!=null||u.fragment!=null||u.query!=null||u.path !in listOf("","/")){
                    field.error="请填写电脑显示的 HTTPS 地址"
                }else{
                    prefs.edit().putString("url",u.toString()).apply()
                    panel.loadUrl(u.toString())
                    (getSystemService(INPUT_METHOD_SERVICE) as android.view.inputmethod.InputMethodManager).hideSoftInputFromWindow(field.windowToken,0)
                }
            }
        })
        root.addView(line)
        root.addView(panel,LinearLayout.LayoutParams(-1,0,1f))
        setContentView(root)
        panel.keepScreenOn=true
        panel.loadDataWithBaseURL(null,"<body style='background:#070e11;color:#a7e6dc;padding:22px;font:16px sans-serif;line-height:1.8'><h2>FlightPanel</h2>请在电脑上启动局域网服务，核对并信任证书后输入电脑显示的 HTTPS 地址。配对仅在本次连接有效。<p>非官方免费工具。游戏口令只在电脑端输入。</p></body>","text/html","UTF-8",null)
    }
    private lateinit var addressBar: View
    private fun onBackPressedDispatcherCompat(line:View){
        addressBar=line
        if(android.os.Build.VERSION.SDK_INT>=33){
            onBackInvokedDispatcher.registerOnBackInvokedCallback(android.window.OnBackInvokedDispatcher.PRIORITY_DEFAULT){
                if(addressBar.visibility==View.GONE)addressBar.visibility=View.VISIBLE else finish()
            }
        }
    }
    @Deprecated("Legacy system navigation")
    override fun onBackPressed(){
        if(addressBar.visibility==View.GONE)addressBar.visibility=View.VISIBLE else finish()
    }
    override fun onDestroy(){panel.destroy();super.onDestroy()}
}

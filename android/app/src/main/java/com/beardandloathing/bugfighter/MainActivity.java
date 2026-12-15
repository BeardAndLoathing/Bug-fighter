package com.beardandloathing.bugfighter;

import android.app.Activity;
import android.os.Bundle;
import android.webkit.WebSettings;
import android.webkit.WebView;

// Shows web/index.html full-screen. Saves stay in the WebView's localStorage (no cloud save outside claude.ai).
public class MainActivity extends Activity {
    private WebView web;

    @Override protected void onCreate(Bundle state) {
        super.onCreate(state);
        web = new WebView(this);
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setUseWideViewPort(false); // the page has no viewport meta tag; lay it out at the phone's width
        s.setMediaPlaybackRequiresUserGesture(false);
        setContentView(web);
        web.loadUrl("file:///android_asset/index.html");
    }

    // Back opens the pause menu during a fight, otherwise leaves the app.
    @Override public void onBackPressed() {
        web.evaluateJavascript("(()=>{const b=document.getElementById('pauseBtn');if(b&&!b.hidden&&b.offsetParent){b.click();return 1}return 0})()",
            r -> { if (!"1".equals(r)) finish(); });
    }

    @Override protected void onPause() { super.onPause(); web.onPause(); }
    @Override protected void onResume() { super.onResume(); web.onResume(); }
}

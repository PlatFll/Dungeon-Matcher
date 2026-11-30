package com.dungeonmatcher.storage;

import android.security.keystore.KeyGenParameterSpec;
import android.security.keystore.KeyProperties;
import android.util.Base64;
import java.security.KeyStore;
import javax.crypto.KeyGenerator;
import javax.crypto.Mac;
import javax.crypto.SecretKey;

/** Signs a save digest without exporting the installation's Android Keystore key. */
public final class AccountSigner {
    private static final String ALIAS = "DungeonMatcher.Account.v1";
    private static SecretKey key;

    private AccountSigner() {}

    public static synchronized String sign(String encodedDigest, boolean createKey) throws Exception {
        if (key == null) {
            KeyStore store = KeyStore.getInstance("AndroidKeyStore");
            store.load(null);
            key = (SecretKey) store.getKey(ALIAS, null);
            if (key == null && createKey) {
                KeyGenerator generator = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_HMAC_SHA256, "AndroidKeyStore");
                generator.init(new KeyGenParameterSpec.Builder(ALIAS, KeyProperties.PURPOSE_SIGN)
                        .setDigests(KeyProperties.DIGEST_SHA256).setKeySize(256).build());
                key = generator.generateKey();
            }
            if (key == null) throw new java.security.KeyStoreException("Account key unavailable");
        }
        Mac mac = Mac.getInstance("HmacSHA256");
        mac.init(key);
        return Base64.encodeToString(mac.doFinal(Base64.decode(encodedDigest, Base64.NO_WRAP)), Base64.NO_WRAP);
    }
}

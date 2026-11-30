#import <Foundation/Foundation.h>
#import <Security/Security.h>
#import <CommonCrypto/CommonHMAC.h>

// Keychain availability after first unlock also permits the existing suspend checkpoint.
extern "C" int DMAccountTag(const unsigned char *digest, int createKey, unsigned char *tag) {
    @autoreleasepool {
        NSString *service = [NSBundle.mainBundle.bundleIdentifier stringByAppendingString:@".account-save"];
        NSDictionary *identity = @{(__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
                                   (__bridge id)kSecAttrService: service,
                                   (__bridge id)kSecAttrAccount: @"v1"};
        NSMutableDictionary *lookup = [identity mutableCopy];
        lookup[(__bridge id)kSecReturnData] = @YES;
        CFTypeRef result = NULL;
        OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)lookup, &result);
        NSData *key = CFBridgingRelease(result);
        if (status == errSecItemNotFound && createKey) {
            NSMutableData *random = [NSMutableData dataWithLength:32];
            status = SecRandomCopyBytes(kSecRandomDefault, random.length, (uint8_t *)random.mutableBytes);
            if (status != errSecSuccess) return (int)status;
            NSMutableDictionary *item = [identity mutableCopy];
            item[(__bridge id)kSecAttrAccessible] = (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;
            item[(__bridge id)kSecValueData] = random;
            status = SecItemAdd((__bridge CFDictionaryRef)item, NULL);
            key = random;
        }
        if (status != errSecSuccess) return (int)status;
        if (key.length != 32) return (int)errSecDecode;
        CCHmac(kCCHmacAlgSHA256, key.bytes, key.length, digest, 32, tag);
        return 0;
    }
}

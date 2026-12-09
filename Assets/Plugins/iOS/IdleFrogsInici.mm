// Entrar sense sortir del joc a l'iPhone (el C# és Platform/Inici/IniciNatiu.cs):
//  · Sign in with Apple del sistema: torna l'identityToken (JWT) per a Supabase.
//  · Una web d'entrar dins del joc (ASWebAuthenticationSession): torna
//    l'adreça idlefrogs://... sense passar per Safari.
// Les respostes van al GameObject "receptor" amb UnitySendMessage.

#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
#import <AuthenticationServices/AuthenticationServices.h>

// De Unity (Classes/UnityAppController.mm i el motor), amb enllaç de C.
extern "C" void UnitySendMessage(const char* obj, const char* method, const char* msg);
extern "C" UIViewController* UnityGetGLViewController();

static NSString* IFText(const char* c) { return c ? [NSString stringWithUTF8String:c] : @""; }

@interface IdleFrogsInici : NSObject <ASAuthorizationControllerDelegate,
                                      ASAuthorizationControllerPresentationContextProviding,
                                      ASWebAuthenticationPresentationContextProviding>
@property (nonatomic, copy) NSString* receptor;
@property (nonatomic, strong) ASAuthorizationController* controlador;
@property (nonatomic, strong) ASWebAuthenticationSession* sessio;
@end

@implementation IdleFrogsInici

- (void)enviar:(const char*)metode text:(NSString*)text
{
    UnitySendMessage(self.receptor.UTF8String, metode, (text ?: @"").UTF8String);
}

- (UIWindow*)finestra
{
    UIWindow* w = UnityGetGLViewController().view.window;
    return w ?: [UIApplication sharedApplication].keyWindow;
}

- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController*)controller
{
    return [self finestra];
}

- (ASPresentationAnchor)presentationAnchorForWebAuthenticationSession:(ASWebAuthenticationSession*)session
{
    return [self finestra];
}

// --- Sign in with Apple ---

- (void)entrarAmbApple:(NSString*)nonce
{
    ASAuthorizationAppleIDRequest* peticio = [[[ASAuthorizationAppleIDProvider alloc] init] createRequest];
    peticio.requestedScopes = @[ ASAuthorizationScopeEmail ];
    peticio.nonce = nonce;
    self.controlador = [[ASAuthorizationController alloc] initWithAuthorizationRequests:@[ peticio ]];
    self.controlador.delegate = self;
    self.controlador.presentationContextProvider = self;
    [self.controlador performRequests];
}

- (void)authorizationController:(ASAuthorizationController*)controller didCompleteWithAuthorization:(ASAuthorization*)authorization
{
    self.controlador = nil;
    NSString* token = nil;
    if ([authorization.credential isKindOfClass:[ASAuthorizationAppleIDCredential class]])
    {
        NSData* dades = ((ASAuthorizationAppleIDCredential*)authorization.credential).identityToken;
        if (dades) token = [[NSString alloc] initWithData:dades encoding:NSUTF8StringEncoding];
    }
    if (token.length > 0) [self enviar:"AppleFet" text:token];
    else [self enviar:"AppleError" text:@"sense identityToken"];
}

- (void)authorizationController:(ASAuthorizationController*)controller didCompleteWithError:(NSError*)error
{
    self.controlador = nil;
    if (error.code == ASAuthorizationErrorCanceled) [self enviar:"AppleError" text:@"cancel"];
    else [self enviar:"AppleError" text:[NSString stringWithFormat:@"%ld %@", (long)error.code, error.localizedDescription]];
}

// --- La web dins del joc ---

- (void)obrirWeb:(NSString*)url esquema:(NSString*)esquema
{
    NSURL* adreca = [NSURL URLWithString:url];
    if (!adreca) { [self enviar:"WebError" text:@"adreça no vàlida"]; return; }
    __weak IdleFrogsInici* jo = self;
    self.sessio = [[ASWebAuthenticationSession alloc] initWithURL:adreca
                                                callbackURLScheme:esquema
                                                completionHandler:^(NSURL* tornada, NSError* error) {
        IdleFrogsInici* aquest = jo;
        if (!aquest) return;
        aquest.sessio = nil;
        if (tornada) [aquest enviar:"WebFet" text:tornada.absoluteString];
        else if (error.code == ASWebAuthenticationSessionErrorCodeCanceledLogin) [aquest enviar:"WebError" text:@"cancel"];
        else [aquest enviar:"WebError" text:[NSString stringWithFormat:@"%ld %@", (long)error.code, error.localizedDescription]];
    }];
    self.sessio.presentationContextProvider = self;
    if (![self.sessio start])
    {
        self.sessio = nil;
        [self enviar:"WebError" text:@"no s'ha pogut obrir"];
    }
}

@end

static IdleFrogsInici* _inici;

static IdleFrogsInici* IFInici(const char* receptor)
{
    if (!_inici) _inici = [[IdleFrogsInici alloc] init];
    _inici.receptor = IFText(receptor);
    return _inici;
}

extern "C" {

void IdleFrogs_EntrarAmbApple(const char* receptor, const char* nonce)
{
    NSString* n = IFText(nonce);
    IdleFrogsInici* inici = IFInici(receptor);
    dispatch_async(dispatch_get_main_queue(), ^{ [inici entrarAmbApple:n]; });
}

void IdleFrogs_ObrirWeb(const char* receptor, const char* url, const char* esquema)
{
    NSString* u = IFText(url);
    NSString* e = IFText(esquema);
    IdleFrogsInici* inici = IFInici(receptor);
    dispatch_async(dispatch_get_main_queue(), ^{ [inici obrirWeb:u esquema:e]; });
}

}

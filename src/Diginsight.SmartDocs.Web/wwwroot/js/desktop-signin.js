// The standalone access page has no Blazor runtime. The shell replaces its button during hydration.
document.addEventListener('click', async function (event) {
    const button = event.target;
    if (!event.isTrusted || !(button instanceof Element)) return;
    const error = document.getElementById('desktop-signin-error');
    if (!error) return;
    if (!button.matches('.topbar > #desktop-signin, .route-status-actions > #desktop-signin')) {
        error.textContent = '';
        return;
    }
    button.disabled = true;
    button.textContent = 'Signing in...';
    error.textContent = '';
    try {
        const response = await fetch('/_desktop/signin', {
            method: 'POST',
            headers: { 'X-SmartDocs-Desktop': 'signin' },
            redirect: 'error'
        });
        if (response.status === 204) {
            location.reload();
            return;
        }
        error.textContent = response.status === 503
            ? (await response.json()).title
            : 'Could not sign in. Reopen the viewer and try again.';
    } catch {
        error.textContent = 'Could not reach the desktop viewer. Reopen it and try again.';
    } finally {
        button.textContent = 'Sign in';
        button.disabled = false;
    }
});

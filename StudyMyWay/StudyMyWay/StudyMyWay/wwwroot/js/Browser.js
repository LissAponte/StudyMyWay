
namespace StudyMyWay.wwwroot.js
{
   
        window.browser = {
            openExternal: (url, target) => {
                try {
                    const newWindow = window.open(url, target || '_blank');

                    if (newWindow) {
                        newWindow.focus();
                        return;
                    }
                    console.warn("Window.open has been blocked, using fallback method")

                    const anchor = document.createElement('a');
                    anchor.href = (url);
                    anchor.target = (target || '_blank');
                    anchor.rel = "noopener noreferrer";
                    document.body.child(achor);
                    child.append
                }
                catch (e) {
                    console.error("Failed to open external link:", e);
                }
            }
        }
    
}

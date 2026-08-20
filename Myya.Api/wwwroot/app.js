window.myyaAuth = {
    save: (accessToken, refreshToken) => {
        sessionStorage.setItem("myya.accessToken", accessToken);
        sessionStorage.setItem("myya.refreshToken", refreshToken);
    },
    getAccessToken: () => sessionStorage.getItem("myya.accessToken"),
    getRefreshToken: () => sessionStorage.getItem("myya.refreshToken"),
    clear: () => sessionStorage.clear()
};

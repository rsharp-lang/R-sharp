# R# report 包演示

内容块数组可以统一渲染为 markdown、纯文本、HTML 与多种文档格式。

## 二级标题

```r
print(markdown(blocks));
```

> 引用块：多行内容按行渲染。

- 第一项
- 第二项

1. step 1
2. step 2

- [x] 已完成
- [ ] 未完成

R#
: R 语言解释器
Block
: 报告内容块模型

$$
E = mc^2
$$

[^1]: 脚注内容

---

[scibasic.net framework](https://scibasic.net/)

正文段落。